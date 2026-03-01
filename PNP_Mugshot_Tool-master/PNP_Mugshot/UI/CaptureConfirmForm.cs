using System;
using System.Drawing;
using System.Windows.Forms;

namespace PNP_Mugshot.UI
{
    public class CaptureConfirmForm : Form
    {
        private PictureBox pbPreview;
        private Button btnConfirm;
        private Button btnRetake;
        private TableLayoutPanel layoutMain;

        public CaptureConfirmForm(Bitmap capturedImage)
        {
            InitializeControls();
            pbPreview.Image = capturedImage;
        }

        private void InitializeControls()
        {
            this.Text = "Confirm Capture";
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ClientSize = new Size(360, 520);

            layoutMain = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(10)
            };
            layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 85F));
            layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 15F));
            layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            layoutMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            pbPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black
            };
            layoutMain.Controls.Add(pbPreview, 0, 0);
            layoutMain.SetColumnSpan(pbPreview, 2);

            btnConfirm = new Button
            {
                Text = "CONFIRM",
                Dock = DockStyle.Fill,
                BackColor = Color.ForestGreen,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Margin = new Padding(5)
            };
            btnConfirm.FlatAppearance.BorderSize = 0;
            btnConfirm.Click += (s, e) => { this.DialogResult = DialogResult.OK; this.Close(); };

            btnRetake = new Button
            {
                Text = "RETAKE",
                Dock = DockStyle.Fill,
                BackColor = Color.Gray,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Margin = new Padding(5)
            };
            btnRetake.FlatAppearance.BorderSize = 0;
            btnRetake.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            layoutMain.Controls.Add(btnConfirm, 0, 1);
            layoutMain.Controls.Add(btnRetake, 1, 1);

            this.Controls.Add(layoutMain);
            this.AcceptButton = btnConfirm;
            this.CancelButton = btnRetake;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                pbPreview?.Dispose();
                btnConfirm?.Dispose();
                btnRetake?.Dispose();
                layoutMain?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
