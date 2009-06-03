using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace PSPFont
{
    public partial class VisualEdit : Form
    {
        byte[][] img;
        Brush[] brushes;
        Color[] colors;
        byte SelectedColor = 0;
        bool rv = false;
        bool edited = false;

        public static FontBitmap show(FontBitmap img)
        {
            VisualEdit ve = new VisualEdit();

            ve.img = new byte[img.h][];

            for (int y = 0; y < img.h; y++)
            {
                ve.img[y] = new byte[img.w];
                for (int x = 0; x < img.w; x++)
                {
                    ve.img[y][x]=img[y][x];
                }
            }
            
            Size sze = ve.Size;
            float wh = (float)img.w / img.h;
            float hw = (float)img.h / img.w;

            if (wh > hw)
            {
                sze.Width = (int)(sze.Height * wh);
            }
            else
            {
                sze.Height = (int)(sze.Width * hw);
            }
            ve.Size = sze;

            ve.ShowDialog();
            if (ve.rv)
            {
                return new FontBitmap(ve.img);
            }
            else
            {
                return img;
            }
        }
        public VisualEdit()
        {
            InitializeComponent();

            brushes = new Brush[16];
            colors = new Color[16];
            for (int i = 0; i < 16; i++)
            {
                colors[i] = Color.FromArgb(i * 255 / 15, i * 255 / 15, i * 255 / 15);
                brushes[i] = new SolidBrush(colors[i]);
            }

            img=new byte[10][];
            
            for(int y=0;y<10;y++)
            {
                img[y]=new byte[10];
                for (int x = 0; x < 10; x++)
                {
                    img[y][x] = 0;
                }
            }
        }

        private void pictureBox2_Paint(object sender, PaintEventArgs e)
        {

            //8x2
            //1 pix border
            //2 pix seperator
            float xpe = (pictureBox2.Size.Width)/8.0f;
            float ype = (pictureBox2.Size.Height) / 2.0f;
            
            Graphics g = e.Graphics;
            
            g.Clear(Color.White);

            for (int i = 0; i < 16; i++)
            {
                int x = i % 8;
                int y = i /8;

                g.FillRectangle(brushes[i], new RectangleF(xpe * x, ype * y, xpe, ype));
                if (SelectedColor == i)
                {
                    g.DrawRectangle(Pens.Blue, new Rectangle((int)(xpe * x), (int)(ype * y), (int)(xpe), (int)(ype)));
                }
            }

        }

        private void pictureBox2_Resize(object sender, EventArgs e)
        {
            pictureBox2.Invalidate();
        }

        private void pictureBox1_Resize(object sender, EventArgs e)
        {
            pictureBox1.Invalidate();
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            
            g.Clear(Color.White);

            float xpe = pictureBox1.Size.Width / (float)img[0].Length;
            float ype = pictureBox1.Size.Height / (float)img.Length;

            for (int y = 0; y < img.Length; y++)
            {
                for (int x = 0; x < img[y].Length; x++)
                {
                    g.FillRectangle(brushes[img[y][x]], new RectangleF(xpe * x, ype * y, xpe, ype));
                }
            }

        }

        void paintpixel(int x, int y)
        {
            if (y >= img.Length || x >= img[0].Length)
                return;
            img[y][x] = SelectedColor;

            pictureBox1.Invalidate();
            edited = true;
        }
        byte getpixel(int x, int y)
        {
            if (y >= img.Length || x >= img[y].Length)
                return 0;
            return img[y][x];
        }
        private void pictureBox1_MouseUp(object sender, MouseEventArgs e)
        {
            float xpe = pictureBox1.Size.Width / (float)img[0].Length;
            float ype = pictureBox1.Size.Height / (float)img.Length;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);

            if (0!=(e.Button & MouseButtons.Right))
            {
                SelectedColor = getpixel(xi, yi);
                pictureBox2.Invalidate();
            }
            else if (0 != (e.Button & MouseButtons.Left))
                paintpixel(xi, yi);
        }

        private void pictureBox1_MouseMove(object sender, MouseEventArgs e)
        {
            float xpe = pictureBox1.Size.Width / (float)img[0].Length;
            float ype = pictureBox1.Size.Height / (float)img.Length;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);

            if (0 != (e.Button & MouseButtons.Right))
            {
                SelectedColor = getpixel(xi, yi);
                pictureBox2.Invalidate();
            }
            else if (0 != (e.Button & MouseButtons.Left))
                paintpixel(xi, yi);
        }

        private void pictureBox1_MouseDown(object sender, MouseEventArgs e)
        {
            float xpe = pictureBox1.Size.Width / (float)img[0].Length;
            float ype = pictureBox1.Size.Height / (float)img.Length;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);

            if (0!=(e.Button & MouseButtons.Right))
            {
                SelectedColor = getpixel(xi, yi);
                pictureBox2.Invalidate();
            }
            else if (0 != (e.Button & MouseButtons.Left))
                paintpixel(xi, yi);

        }

        private void pictureBox2_MouseUp(object sender, MouseEventArgs e)
        {
            float xpe = (pictureBox2.Size.Width) / 8.0f;
            float ype = (pictureBox2.Size.Height) / 2.0f;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);
            SelectedColor = (byte)(xi + yi * 8);
            pictureBox2.Invalidate();
        }

        private void pictureBox2_MouseMove(object sender, MouseEventArgs e)
        {
            if (0==(e.Button & MouseButtons.Left))
                return;

            float xpe = (pictureBox2.Size.Width) / 8.0f;
            float ype = (pictureBox2.Size.Height) / 2.0f;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);
            byte newSelectedColor = (byte)(xi + yi * 8);
            if (newSelectedColor >= 16)
                return;
            SelectedColor = newSelectedColor;
            pictureBox2.Invalidate();
        }

        private void pictureBox2_MouseDown(object sender, MouseEventArgs e)
        {
            float xpe = (pictureBox2.Size.Width) / 8.0f;
            float ype = (pictureBox2.Size.Height) / 2.0f;

            int xi = (int)(e.X / xpe);
            int yi = (int)(e.Y / ype);
            SelectedColor = (byte)(xi + yi * 8);
            pictureBox2.Invalidate();
        }

        private void VisualEdit_FormClosed(object sender, FormClosedEventArgs e)
        {
            if (edited)
                if (MessageBox.Show("Do you want to save the changes ?", "PSPFont", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    rv = true;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            //Add X
            for (int y = 0; y < img.Length; y++)
            {
                Array.Resize(ref img[y], img[y].Length + 1);
                img[y][img[y].Length - 1] = 0;
            }
            pictureBox1.Invalidate();
            edited = true;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            //Add Y
            Array.Resize(ref img, img.Length + 1);
            img[img.Length - 1] = new byte[img[0].Length];

            pictureBox1.Invalidate();
            edited = true;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            //Add X
            button1_Click(sender, e);
            //scroll right
            for (int y = 0; y < img.Length; y++)
            {
                for (int x = img[0].Length-1; x >=1 ; x--)
                {
                    img[y][x] = img[y][x-1];
                    if (x == 1)
                        img[y][x - 1] = 0;

                }
            }
            pictureBox1.Invalidate();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            //Add y
            button2_Click(sender, e);
            //scroll down
            for (int y = img.Length - 1; y >= 1; y--)
            {
                for (int x = 0; x <img[0].Length; x++)
                {
                    img[y][x] = img[y-1][x];
                    if (y == 1)
                        img[y-1][x] = 0;

                }
            }
            pictureBox1.Invalidate();
        }
    }
}