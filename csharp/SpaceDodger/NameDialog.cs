using System;
using System.Drawing;
using System.Windows.Forms;

namespace SpaceDodger;

// Fereastra mica in care jucatorul isi introduce numele
class NameDialog : Form
{
    readonly TextBox box = new() { MaxLength = 20, Left = 20, Top = 45, Width = 240 };

    public string PlayerName =>
        string.IsNullOrWhiteSpace(box.Text) ? "Jucator" : box.Text.Trim();

    public NameDialog(string defaultName)
    {
        Text = "Space Dodger";
        ClientSize = new Size(280, 130);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;

        var label = new Label { Text = "Numele tau:", Left = 20, Top = 18, AutoSize = true };
        box.Text = defaultName;

        var ok = new Button
        {
            Text = "Joaca",
            Left = 180,
            Top = 85,
            Width = 80,
            DialogResult = DialogResult.OK
        };

        Controls.Add(label);
        Controls.Add(box);
        Controls.Add(ok);
        AcceptButton = ok;
    }
}
