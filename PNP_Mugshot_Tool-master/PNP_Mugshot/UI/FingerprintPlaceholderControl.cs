using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using PNP_Mugshot;
using PNP_Mugshot.Models;

namespace PNP_Mugshot.UI
{
    public class FingerprintPlaceholderControl : UserControl
    {
        private PictureBox _pictureBox;
        private Button _btnScan;
        private Button _btnUpload;
        private Button _btnDelete;
        private Label _lblTitle;
        private Label _lblStatus;
        private Panel _imagePanel;
        private TableLayoutPanel _buttonPanel;

        private FingerprintState _state = FingerprintState.Idle;
        private Bitmap _currentImage;

        private static readonly Color BorderIdle = Color.FromArgb(180, 180, 180);
        private static readonly Color BorderReady = Color.FromArgb(0, 120, 215);
        private static readonly Color BorderScanning = Color.DarkOrange;
        private static readonly Color BorderSuccess = Color.ForestGreen;
        private static readonly Color BorderError = Color.Crimson;
        private static readonly Color BorderSaved = Color.FromArgb(60, 140, 60);

        public event EventHandler ScanRequested;
        public event EventHandler<Bitmap> ImageChanged;
        public event EventHandler ImageCleared;

        public FingerprintType FingerprintSlot { get; set; }

        public string Title
        {
            get => _lblTitle.Text;
            set => _lblTitle.Text = value;
        }

        public FingerprintState State
        {
            get => _state;
            set => SetState(value);
        }

        public Bitmap CurrentImage => _currentImage;

        public FingerprintPlaceholderControl()
        {
            BuildLayout();
            SetState(FingerprintState.Idle);
        }

        private void BuildLayout()
        {
            int baseWidth = 90;
            int baseHeight = (int)(baseWidth / Constants.FingerprintPlaceholderAspectRatio);
            this.MinimumSize = new Size(baseWidth, baseHeight + 76);
            this.Padding = new Padding(4);
            this.BackColor = Color.White;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

            _lblTitle = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 30, 80),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Fingerprint"
            };

            _imagePanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(2),
                BackColor = Color.WhiteSmoke
            };
            _imagePanel.Paint += ImagePanel_Paint;

            _pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.WhiteSmoke,
                Cursor = Cursors.Hand,
                TabStop = false
            };
            _pictureBox.Click += PictureBox_Click;
            _imagePanel.Controls.Add(_pictureBox);

            _buttonPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 2, 0, 0),
                Padding = Padding.Empty
            };
            _buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            _buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.3f));
            _buttonPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.4f));

            _btnScan = CreateActionButton("Scan", Color.FromArgb(0, 120, 215));
            _btnScan.AccessibleName = "Scan fingerprint";
            _btnScan.Click += BtnScan_Click;

            _btnUpload = CreateActionButton("Upload", Color.FromArgb(100, 100, 100));
            _btnUpload.AccessibleName = "Upload fingerprint image";
            _btnUpload.Click += BtnUpload_Click;

            _btnDelete = CreateActionButton("Delete", Color.FromArgb(180, 50, 50));
            _btnDelete.AccessibleName = "Delete fingerprint image";
            _btnDelete.Visible = false;
            _btnDelete.Click += BtnDelete_Click;

            _buttonPanel.Controls.Add(_btnScan, 0, 0);
            _buttonPanel.Controls.Add(_btnUpload, 1, 0);
            _buttonPanel.Controls.Add(_btnDelete, 2, 0);

            _lblStatus = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8F, FontStyle.Italic),
                ForeColor = Color.Gray,
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Idle"
            };
            _lblStatus.AccessibleName = "Fingerprint status";

            root.Controls.Add(_lblTitle, 0, 0);
            root.Controls.Add(_imagePanel, 0, 1);
            root.Controls.Add(_buttonPanel, 0, 2);
            root.Controls.Add(_lblStatus, 0, 3);

            this.Controls.Add(root);

            this.AccessibleRole = AccessibleRole.Grouping;
        }

        private static Button CreateActionButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                BackColor = backColor,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(1, 0, 1, 0),
                FlatAppearance = { BorderSize = 0 },
                TabStop = true
            };
        }

        private void ImagePanel_Paint(object sender, PaintEventArgs e)
        {
            var panel = (Panel)sender;
            Color borderColor = GetBorderColorForState(_state);
            int thickness = _state == FingerprintState.Idle ? 1 : 2;

            using (var pen = new Pen(borderColor, thickness))
            {
                var rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                e.Graphics.DrawRectangle(pen, rect);
            }

            if (_currentImage == null && _state == FingerprintState.Idle)
            {
                DrawFingerprintIcon(e.Graphics, panel.ClientRectangle);
            }
        }

        private static void DrawFingerprintIcon(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = bounds.Width / 2;
            int cy = bounds.Height / 2;

            using (var pen = new Pen(Color.FromArgb(200, 200, 200), 1.5f))
            {
                for (int i = 1; i <= 5; i++)
                {
                    int rx = 6 * i;
                    int ry = 8 * i;
                    g.DrawEllipse(pen, cx - rx, cy - ry, rx * 2, ry * 2);
                }
            }
        }

        private Color GetBorderColorForState(FingerprintState state)
        {
            switch (state)
            {
                case FingerprintState.Ready: return BorderReady;
                case FingerprintState.Scanning: return BorderScanning;
                case FingerprintState.Success: return BorderSuccess;
                case FingerprintState.Saved: return BorderSaved;
                case FingerprintState.Error: return BorderError;
                default: return BorderIdle;
            }
        }

        private void SetState(FingerprintState state)
        {
            _state = state;

            switch (state)
            {
                case FingerprintState.Idle:
                    _lblStatus.Text = "Idle";
                    _lblStatus.ForeColor = Color.Gray;
                    _btnScan.Enabled = true;
                    _btnUpload.Enabled = true;
                    _btnDelete.Visible = false;
                    break;
                case FingerprintState.Ready:
                    _lblStatus.Text = "Ready to scan";
                    _lblStatus.ForeColor = Color.FromArgb(0, 120, 215);
                    _btnScan.Enabled = false;
                    _btnUpload.Enabled = false;
                    _btnDelete.Visible = false;
                    break;
                case FingerprintState.Scanning:
                    _lblStatus.Text = "Scanning\u2026";
                    _lblStatus.ForeColor = Color.DarkOrange;
                    _btnScan.Enabled = false;
                    _btnUpload.Enabled = false;
                    _btnDelete.Visible = false;
                    break;
                case FingerprintState.Success:
                    _lblStatus.Text = "Captured";
                    _lblStatus.ForeColor = Color.ForestGreen;
                    _btnScan.Enabled = true;
                    _btnUpload.Enabled = true;
                    _btnDelete.Visible = true;
                    break;
                case FingerprintState.Saved:
                    _lblStatus.Text = "Saved";
                    _lblStatus.ForeColor = Color.FromArgb(60, 140, 60);
                    _btnScan.Enabled = true;
                    _btnUpload.Enabled = true;
                    _btnDelete.Visible = true;
                    break;
                case FingerprintState.Error:
                    _lblStatus.Text = "Error \u2014 Retry";
                    _lblStatus.ForeColor = Color.Crimson;
                    _btnScan.Enabled = true;
                    _btnUpload.Enabled = true;
                    _btnDelete.Visible = _currentImage != null;
                    break;
            }

            _imagePanel.Invalidate();
        }

        public void SetImage(Bitmap image)
        {
            _currentImage?.Dispose();
            _currentImage = image;
            _pictureBox.Image = image;
            SetState(FingerprintState.Success);
            ImageChanged?.Invoke(this, image);
        }

        public void ClearImage()
        {
            _pictureBox.Image = null;
            _currentImage?.Dispose();
            _currentImage = null;
            SetState(FingerprintState.Idle);
            ImageCleared?.Invoke(this, EventArgs.Empty);
        }

        private void PictureBox_Click(object sender, EventArgs e)
        {
            if (_currentImage == null)
                BtnScan_Click(sender, e);
        }

        private void BtnScan_Click(object sender, EventArgs e)
        {
            ScanRequested?.Invoke(this, EventArgs.Empty);
        }

        private void BtnUpload_Click(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Select fingerprint image";
                dlg.Filter = "Image Files|*.png;*.jpg;*.jpeg|PNG|*.png|JPEG|*.jpg;*.jpeg";
                dlg.FilterIndex = 1;

                if (dlg.ShowDialog(this.FindForm()) != DialogResult.OK)
                    return;

                var fileInfo = new FileInfo(dlg.FileName);
                if (fileInfo.Length > Constants.MaxFingerprintFileSizeBytes)
                {
                    MessageBox.Show(
                        $"File exceeds the maximum allowed size of {Constants.MaxFingerprintFileSizeBytes / (1024 * 1024)} MB.",
                        "File Too Large", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    var bmp = new Bitmap(dlg.FileName);
                    SetImage(bmp);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Failed to load image: " + ex.Message,
                        "Upload Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    SetState(FingerprintState.Error);
                }
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show(
                "Remove this fingerprint image?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
                ClearImage();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _currentImage?.Dispose();
            base.Dispose(disposing);
        }
    }
}
