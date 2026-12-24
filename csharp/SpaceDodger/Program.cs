using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace SpaceDodger;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        System.Windows.Forms.Application.Run(new GameForm());
    }
}

class GameForm : Form
{
    class Obj
    {
        public float X, Y, Size, Speed, Rot, RotSpeed;
        public bool Star;
    }

    const int W = 600, H = 700;

    readonly List<Obj> objs = new();
    readonly List<(float x, float y, float s)> bg = new();
    readonly Random rnd = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };

    float playerX = W / 2f;
    int score, lives, best, invul;
    bool over, left, right;

    // --- baza de date ---
    string playerName = "Jucator";
    int playerId;
    bool dbOk;
    List<ScoreEntry> top = new();

    public GameForm()
    {
        Text = "Space Dodger";
        ClientSize = new Size(W, H);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(8, 8, 25);

        for (int i = 0; i < 80; i++)
            bg.Add((rnd.Next(W), rnd.Next(H), 0.5f + (float)rnd.NextDouble() * 2f));

        Reset();
        timer.Tick += (_, _) => { Update_(); Invalidate(); };
    }

    // Dupa ce apare fereastra: cerem numele, incarcam recordul, apoi pornim jocul
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            Database.Init();
            using var dlg = new NameDialog(playerName);
            dlg.ShowDialog(this);
            playerName = dlg.PlayerName;
            playerId = Database.GetOrCreatePlayer(playerName);
            best = Database.GetBestScore(playerId);
            top = Database.GetTop(10);
            dbOk = true;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Nu m-am putut conecta la baza de date:\n" + ex.Message +
                "\nJocul porneste fara salvarea scorurilor.", "Eroare baza de date");
        }
        timer.Start();
    }

    // Apelata o singura data, cand se termina partida
    void OnGameOver()
    {
        if (!dbOk) return;
        try
        {
            Database.SaveScore(playerId, score);
            top = Database.GetTop(10);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Nu am putut salva scorul:\n" + ex.Message, "Eroare baza de date");
        }
    }

    void Reset()
    {
        objs.Clear();
        score = 0;
        lives = 3;
        invul = 0;
        over = false;
        playerX = W / 2f;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) left = true;
        if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) right = true;
        if (e.KeyCode == Keys.Enter && over) Reset();
        base.OnKeyDown(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left || e.KeyCode == Keys.A) left = false;
        if (e.KeyCode == Keys.Right || e.KeyCode == Keys.D) right = false;
        base.OnKeyUp(e);
    }

    RectangleF PlayerRect => new(playerX - 20, H - 70, 40, 40);

    void Update_()
    {
        // fundal cu stele
        for (int i = 0; i < bg.Count; i++)
        {
            var b = bg[i];
            b.y += b.s;
            if (b.y > H) { b.y = 0; b.x = rnd.Next(W); }
            bg[i] = b;
        }

        if (over) return;

        // miscare jucator
        if (left) playerX -= 7;
        if (right) playerX += 7;
        playerX = Math.Clamp(playerX, 25, W - 25);

        if (invul > 0) invul--;

        // dificultate
        float level = 1 + score / 100f;
        double spawnChance = Math.Min(0.03 + level * 0.006, 0.12);
        if (rnd.NextDouble() < spawnChance)
        {
            bool star = rnd.NextDouble() < 0.22;
            objs.Add(new Obj
            {
                X = rnd.Next(30, W - 30),
                Y = -30,
                Star = star,
                Size = star ? 26 : rnd.Next(24, 56),
                Speed = (star ? 3.5f : 3f) + level * 0.5f + (float)rnd.NextDouble() * 2f,
                RotSpeed = ((float)rnd.NextDouble() - 0.5f) * 6f
            });
        }

        var pr = PlayerRect;
        for (int i = objs.Count - 1; i >= 0; i--)
        {
            var o = objs[i];
            o.Y += o.Speed;
            o.Rot += o.RotSpeed;

            var rect = new RectangleF(o.X - o.Size / 2.2f, o.Y - o.Size / 2.2f, o.Size / 1.1f, o.Size / 1.1f);
            if (rect.IntersectsWith(pr))
            {
                if (o.Star)
                {
                    score += 10;
                    objs.RemoveAt(i);
                    continue;
                }
                if (invul == 0)
                {
                    lives--;
                    invul = 90;
                    objs.RemoveAt(i);
                    if (lives <= 0)
                    {
                        over = true;
                        best = Math.Max(best, score);
                        OnGameOver();
                    }
                    continue;
                }
            }

            if (o.Y > H + 40)
            {
                if (!o.Star) score += 1; // punct pentru fiecare asteroid evitat
                objs.RemoveAt(i);
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        // stele de fundal
        foreach (var b in bg)
        {
            int a = (int)(60 + b.s * 60);
            using var br = new SolidBrush(Color.FromArgb(Math.Min(a, 255), 255, 255, 255));
            g.FillEllipse(br, b.x, b.y, b.s + 1, b.s + 1);
        }

        // obiecte
        foreach (var o in objs)
        {
            var state = g.Save();
            g.TranslateTransform(o.X, o.Y);
            g.RotateTransform(o.Rot);
            if (o.Star)
            {
                using var br = new SolidBrush(Color.Gold);
                using var pen = new Pen(Color.Orange, 2);
                var pts = StarPoints(o.Size / 2f, o.Size / 4.5f);
                g.FillPolygon(br, pts);
                g.DrawPolygon(pen, pts);
            }
            else
            {
                float r = o.Size / 2f;
                using var br = new SolidBrush(Color.FromArgb(120, 110, 100));
                using var pen = new Pen(Color.FromArgb(70, 60, 55), 3);
                g.FillEllipse(br, -r, -r, o.Size, o.Size);
                g.DrawEllipse(pen, -r, -r, o.Size, o.Size);
                using var crater = new SolidBrush(Color.FromArgb(90, 80, 72));
                g.FillEllipse(crater, -r * 0.5f, -r * 0.4f, r * 0.5f, r * 0.5f);
                g.FillEllipse(crater, r * 0.1f, r * 0.1f, r * 0.4f, r * 0.4f);
            }
            g.Restore(state);
        }

        // nava (palpaie cand e invulnerabila)
        if (!over && (invul == 0 || (invul / 6) % 2 == 0))
        {
            float x = playerX, y = H - 70;
            using var body = new SolidBrush(Color.FromArgb(80, 200, 255));
            using var wing = new SolidBrush(Color.FromArgb(40, 120, 200));
            using var flame = new SolidBrush(Color.OrangeRed);
            g.FillPolygon(flame, new[] { new PointF(x - 7, y + 38), new PointF(x + 7, y + 38), new PointF(x, y + 52 + rnd.Next(8)) });
            g.FillPolygon(wing, new[] { new PointF(x - 24, y + 40), new PointF(x, y + 10), new PointF(x + 24, y + 40) });
            g.FillPolygon(body, new[] { new PointF(x, y - 4), new PointF(x - 12, y + 40), new PointF(x + 12, y + 40) });
        }

        // HUD
        using var font = new System.Drawing.Font("Segoe UI", 16, FontStyle.Bold);
        g.DrawString($"Scor: {score}", font, Brushes.White, 12, 8);
        g.DrawString($"Record: {best}", font, Brushes.Gold, 12, 38);
        g.DrawString(playerName, font, Brushes.LightSkyBlue, 12, 68);
        for (int i = 0; i < lives; i++)
            g.FillEllipse(Brushes.Crimson, W - 40 - i * 30, 14, 22, 22);

        if (over)
        {
            using var big = new System.Drawing.Font("Segoe UI", 40, FontStyle.Bold);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.FillRectangle(new SolidBrush(Color.FromArgb(150, 0, 0, 0)), 0, 0, W, H);
            g.DrawString("GAME OVER", big, Brushes.White, new RectangleF(0, H / 2f - 80, W, 80), sf);
            g.DrawString($"Scor: {score}", font, Brushes.Gold, new RectangleF(0, H / 2f, W, 40), sf);
            g.DrawString("Apasa ENTER pentru a juca din nou", font, Brushes.White, new RectangleF(0, H / 2f + 50, W, 40), sf);

            if (top.Count > 0)
            {
                using var small = new System.Drawing.Font("Segoe UI", 11, FontStyle.Bold);
                g.DrawString("TOP 10", small, Brushes.Gold, new RectangleF(0, 455, W, 24), sf);
                for (int i = 0; i < top.Count; i++)
                {
                    string line = $"{i + 1}. {top[i].Name} - {top[i].Score}";
                    var brush = string.Equals(top[i].Name, playerName, StringComparison.OrdinalIgnoreCase)
                        ? Brushes.LightSkyBlue : Brushes.White;
                    g.DrawString(line, small, brush, new RectangleF(0, 482 + i * 20, W, 20), sf);
                }
            }
        }
    }

    static PointF[] StarPoints(float outer, float inner)
    {
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double ang = -Math.PI / 2 + i * Math.PI / 5;
            float r = i % 2 == 0 ? outer : inner;
            pts[i] = new PointF((float)Math.Cos(ang) * r, (float)Math.Sin(ang) * r);
        }
        return pts;
    }
}
