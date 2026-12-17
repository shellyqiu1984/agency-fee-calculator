using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace AgencyFee
{
    internal static class Theme
    {
        // 白色为主 + 天蓝色点缀，保持轻盈、清爽的视觉。
        public static readonly Color Navy = Color.FromArgb(238, 248, 255);
        public static readonly Color Navy2 = Color.FromArgb(220, 239, 255);
        public static readonly Color Sidebar = Color.White;
        public static readonly Color SidebarHover = Color.FromArgb(241, 248, 255);
        public static readonly Color SidebarSelected = Color.FromArgb(225, 240, 255);
        public static readonly Color Gold = Color.FromArgb(45, 127, 191); // 深一档的天蓝，用于激活态
        public static readonly Color Teal = Color.FromArgb(74, 157, 224);
        public static readonly Color TealDark = Color.FromArgb(45, 127, 191);
        public static readonly Color TealLight = Color.FromArgb(157, 211, 247);
        public static readonly Color MintPale = Color.FromArgb(234, 245, 255);
        public static readonly Color SkyPale = Color.FromArgb(220, 238, 255);
        public static readonly Color Bg = Color.FromArgb(248, 251, 255);
        public static readonly Color Card = Color.White;
        public static readonly Color Border = Color.FromArgb(220, 234, 245);
        public static readonly Color BorderStrong = Color.FromArgb(190, 216, 236);
        public static readonly Color Text = Color.FromArgb(30, 58, 82);
        public static readonly Color Muted = Color.FromArgb(109, 129, 148);
        public static readonly Color Subtle = Color.FromArgb(155, 176, 195);
        public static readonly Color GridAlt = Color.FromArgb(248, 251, 255);
        public static readonly Color GridHeader = Color.FromArgb(237, 246, 255);
        public static readonly Color Danger = Color.FromArgb(205, 82, 82);
        public static readonly Color Success = Color.FromArgb(46, 139, 110);

        public static Font F(float size)
        {
            return new Font("Microsoft YaHei UI", size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font F(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }

        public static Font Number(float size, FontStyle style)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static GraphicsPath RoundedPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0f)
            {
                path.AddRectangle(rect);
                path.CloseFigure();
                return path;
            }

            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static Label Label(string text, float size, Color color, FontStyle style)
        {
            Label label = new Label();
            label.Text = text;
            label.Font = F(size, style);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.AutoSize = false;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.UseMnemonic = false;
            return label;
        }

        public static Label Label(string text, float size, Color color)
        {
            return Label(text, size, color, FontStyle.Regular);
        }

        public static DataGridView Grid()
        {
            DataGridView grid = new DataGridView();
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AllowUserToResizeColumns = false;
            grid.AllowUserToOrderColumns = false;
            grid.ReadOnly = true;
            grid.RowHeadersVisible = false;
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = Color.White;
            grid.GridColor = Color.FromArgb(232, 243, 239);
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.EnableHeadersVisualStyles = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 32;
            grid.RowTemplate.Height = 28;
            grid.Font = F(9f);
            grid.ColumnHeadersDefaultCellStyle.BackColor = GridHeader;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(79, 111, 136);
            grid.ColumnHeadersDefaultCellStyle.Font = F(8.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeader;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Text;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 240, 255);
            grid.DefaultCellStyle.SelectionForeColor = Text;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.AlternatingRowsDefaultCellStyle.BackColor = GridAlt;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(225, 240, 255);
            grid.ClipboardCopyMode = DataGridViewClipboardCopyMode.EnableAlwaysIncludeHeaderText;
            grid.TabStop = false;
            return grid;
        }

        public static void ConfigureGridColumn(DataGridViewColumn col, string header, int weight, bool rightAlign)
        {
            col.HeaderText = header;
            col.FillWeight = weight;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.HeaderCell.Style.Alignment = rightAlign
                ? DataGridViewContentAlignment.MiddleRight
                : DataGridViewContentAlignment.MiddleLeft;
            col.DefaultCellStyle.Alignment = rightAlign
                ? DataGridViewContentAlignment.MiddleRight
                : DataGridViewContentAlignment.MiddleLeft;
        }
    }
}
