using System;
using System.Drawing;
using System.Windows.Forms;
using PNP_Mugshot.Utils;

namespace PNP_Mugshot.UI
{
    public class ImageEditorForm : Form
    {
        private PictureBox pbEditor;
        private Button btnCrop;
        private Button btnRotate;
        private Button btnFlipH;
        private Button btnFlipV;
        private Button btnRetake;
        private Button btnDone;
        private TableLayoutPanel layoutMain;
        private FlowLayoutPanel toolBar;

        private Bitmap _workingImage;
        private bool _isCropping;
        private Point _cropStart;
        private Rectangle _cropRect;

        /// <summary>
        /// The resulting edited bitmap. Only valid when DialogResult is OK.
        /// </summary>
        public Bitmap ResultImage { get; private set; }

        public ImageEditorForm(Bitmap sourceImage)
        {
            _workingImage = (Bitmap)sourceImage.Clone();
            InitializeControls();
            RefreshPreview();
        }

        private void InitializeControls()
        {
            this.Text = "Edit Image";
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimumSize = new Size(500, 550);
            this.ClientSize = new Size(520, 620);

            layoutMain = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(8)
            };
            layoutMain.RowStyles.Add(new RowStyle(SizeType.Percent, 80F));
            layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
            layoutMain.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

            pbEditor = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Black,
                Cursor = Cursors.Cross
            };
            pbEditor.MouseDown += PbEditor_MouseDown;
            pbEditor.MouseMove += PbEditor_MouseMove;
            pbEditor.MouseUp += PbEditor_MouseUp;
            pbEditor.Paint += PbEditor_Paint;
            layoutMain.Controls.Add(pbEditor, 0, 0);

            toolBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0)
            };

            btnCrop = CreateToolButton("CROP", Color.Teal);
            btnCrop.Click += BtnCrop_Click;
            toolBar.Controls.Add(btnCrop);

            btnRotate = CreateToolButton("ROTATE 90", Color.SteelBlue);
            btnRotate.Click += BtnRotate_Click;
            toolBar.Controls.Add(btnRotate);

            btnFlipH = CreateToolButton("FLIP H", Color.SlateGray);
            btnFlipH.Click += BtnFlipH_Click;
            toolBar.Controls.Add(btnFlipH);

            btnFlipV = CreateToolButton("FLIP V", Color.SlateGray);
            btnFlipV.Click += BtnFlipV_Click;
            toolBar.Controls.Add(btnFlipV);

            layoutMain.Controls.Add(toolBar, 0, 1);

            var bottomBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };

            btnDone = CreateToolButton("DONE", Color.ForestGreen);
            btnDone.Click += (s, e) =>
            {
                ResultImage = (Bitmap)_workingImage.Clone();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            bottomBar.Controls.Add(btnDone);

            btnRetake = CreateToolButton("RETAKE", Color.Firebrick);
            btnRetake.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Retry;
                this.Close();
            };
            bottomBar.Controls.Add(btnRetake);

            layoutMain.Controls.Add(bottomBar, 0, 2);

            this.Controls.Add(layoutMain);
        }

        private Button CreateToolButton(string text, Color backColor)
        {
            return new Button
            {
                Text = text,
                BackColor = backColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Size = new Size(90, 38),
                Margin = new Padding(4, 4, 4, 4)
            };
        }

        private void RefreshPreview()
        {
            pbEditor.Image?.Dispose();
            pbEditor.Image = (Bitmap)_workingImage.Clone();
        }

        private void BtnRotate_Click(object sender, EventArgs e)
        {
            var rotated = ImageUtils.Rotate90(_workingImage);
            _workingImage.Dispose();
            _workingImage = rotated;
            RefreshPreview();
        }

        private void BtnFlipH_Click(object sender, EventArgs e)
        {
            var flipped = ImageUtils.FlipHorizontal(_workingImage);
            _workingImage.Dispose();
            _workingImage = flipped;
            RefreshPreview();
        }

        private void BtnFlipV_Click(object sender, EventArgs e)
        {
            var flipped = ImageUtils.FlipVertical(_workingImage);
            _workingImage.Dispose();
            _workingImage = flipped;
            RefreshPreview();
        }

        private void BtnCrop_Click(object sender, EventArgs e)
        {
            if (!_isCropping)
            {
                _isCropping = true;
                btnCrop.Text = "APPLY";
                _cropRect = Rectangle.Empty;
                pbEditor.Invalidate();
            }
            else
            {
                ApplyCrop();
            }
        }

        private void ApplyCrop()
        {
            _isCropping = false;
            btnCrop.Text = "CROP";

            if (_cropRect.Width <= 0 || _cropRect.Height <= 0)
                return;

            var imageRect = GetImageRectInPictureBox();
            if (imageRect.Width <= 0 || imageRect.Height <= 0)
                return;

            float scaleX = (float)_workingImage.Width / imageRect.Width;
            float scaleY = (float)_workingImage.Height / imageRect.Height;

            int imgCropX = (int)((_cropRect.X - imageRect.X) * scaleX);
            int imgCropY = (int)((_cropRect.Y - imageRect.Y) * scaleY);
            int imgCropW = (int)(_cropRect.Width * scaleX);
            int imgCropH = (int)(_cropRect.Height * scaleY);

            var cropInImage = new Rectangle(imgCropX, imgCropY, imgCropW, imgCropH);

            try
            {
                var cropped = ImageUtils.CropRectangle(_workingImage, cropInImage);
                _workingImage.Dispose();
                _workingImage = cropped;
                RefreshPreview();
            }
            catch (ArgumentException)
            {
                MessageBox.Show("Invalid crop area. Please try again.", "Crop Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private Rectangle GetImageRectInPictureBox()
        {
            if (pbEditor.Image == null)
                return Rectangle.Empty;

            float imgAspect = (float)pbEditor.Image.Width / pbEditor.Image.Height;
            float boxAspect = (float)pbEditor.ClientSize.Width / pbEditor.ClientSize.Height;

            int dispW, dispH, dispX, dispY;

            if (imgAspect > boxAspect)
            {
                dispW = pbEditor.ClientSize.Width;
                dispH = (int)(dispW / imgAspect);
                dispX = 0;
                dispY = (pbEditor.ClientSize.Height - dispH) / 2;
            }
            else
            {
                dispH = pbEditor.ClientSize.Height;
                dispW = (int)(dispH * imgAspect);
                dispX = (pbEditor.ClientSize.Width - dispW) / 2;
                dispY = 0;
            }

            return new Rectangle(dispX, dispY, dispW, dispH);
        }

        private void PbEditor_MouseDown(object sender, MouseEventArgs e)
        {
            if (!_isCropping) return;
            _cropStart = e.Location;
            _cropRect = Rectangle.Empty;
        }

        private void PbEditor_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isCropping || e.Button != MouseButtons.Left) return;

            int x = Math.Min(_cropStart.X, e.X);
            int y = Math.Min(_cropStart.Y, e.Y);
            int w = Math.Abs(e.X - _cropStart.X);
            int h = Math.Abs(e.Y - _cropStart.Y);

            _cropRect = new Rectangle(x, y, w, h);
            pbEditor.Invalidate();
        }

        private void PbEditor_MouseUp(object sender, MouseEventArgs e)
        {
            if (!_isCropping) return;
            pbEditor.Invalidate();
        }

        private void PbEditor_Paint(object sender, PaintEventArgs e)
        {
            if (!_isCropping || _cropRect.Width <= 0 || _cropRect.Height <= 0)
                return;

            using (var pen = new Pen(Color.Red, 2))
            {
                e.Graphics.DrawRectangle(pen, _cropRect);
            }

            using (var brush = new SolidBrush(Color.FromArgb(80, Color.Red)))
            {
                e.Graphics.FillRectangle(brush, _cropRect);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _workingImage?.Dispose();
                pbEditor?.Dispose();
                toolBar?.Dispose();
                layoutMain?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
