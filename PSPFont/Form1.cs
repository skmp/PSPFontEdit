using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace PSPFont
{
    public partial class Form1 : Form
    {
        //pspFont p;
       // pspGlyph glyph;
        //FontGlyph[] fg;
        Fonty font;
        FontGlyph SelectedGlyph;
        Brush[] colors = new Brush[16];

        class StrObj
        {
            public StrObj(FontGlyph g,int i)
            {
                ucs2 = (char)(i);
                str = "Glyph " + i.ToString() + " " + (g == null ? "-1" : g.charid.ToString()) + " " + ucs2;
                glyph = g;
            }
            public string str;
            public FontGlyph glyph;
            public char ucs2;
            public override string ToString()
            {
                return str;
            }
        }
        StrObj GetStr(int i)
        {
            return new StrObj(font.ucs2[i], i);
        }
        public Form1()
        {
            InitializeComponent();
            
            for (int i = 0; i < 16; i++)
            {
                colors[i] = new SolidBrush(Color.FromArgb(i * 255 / 15, i * 255 / 15, i * 255 / 15));
            }

            //p = new pspFont("c:\\jpn0.pgf");
            OpenFileDialog dlg = new OpenFileDialog();
            dlg.Filter = "PSP Font Files (*.pgf)|*.pgf";
            dlg.FileName = "jpn0.pgf";

            if (dlg.ShowDialog() == DialogResult.OK)
            {
                font = pspFont.LoadFont(dlg.FileName);
                pspFont.SaveFont(font, dlg.FileName + ".editor.0");

                //fg = p.GetChars();
                for (int i = 0; i < font.Glyphs.Length; i++)
                {
                    if (font[i] != null)
                        listBox1.Items.Add(GetStr((int)font[i].ucs2));
                }
            }
        }

        private void listBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

            //int charid = p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min);
            if (listBox1.SelectedIndex == -1)
                SelectedGlyph = null;
            else
                SelectedGlyph = ((StrObj)listBox1.Items[listBox1.SelectedIndex]).glyph;

            if (SelectedGlyph == null)
            {
                label2.Text = "Missing :)";
            }
            else
            {
                label2.Text = SelectedGlyph.ToString();
            }

            pictureBox1.Invalidate();
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            FontGlyph glyph = SelectedGlyph;

            g.Clear(Color.Pink);

            if (glyph == null)
            {
                
            }
            else
            {
                try
                {
                    g.FillRectangle(Brushes.Blue, 32, 24, glyph.advance[0] * 4, 4);

                    for (int y = 0; y < glyph.bitmap.h; y++)
                    {
                        for (int x = 0; x < glyph.bitmap.w; x++)
                        {
                            g.FillRectangle(colors[glyph.bitmap[y][x]], 32 + x * 4, 32 + y * 4, 4, 4);
                        }
                    }
                    for (int y = 0; y < glyph.bitmap.h; y++)
                    {
                        for (int x = 0; x < glyph.bitmap.w; x++)
                        {
                            g.FillRectangle(colors[glyph.bitmap[y][x]], 32 + x + 16 + glyph.bitmap.w*4, 32 + y, 1, 1);
                        }
                    }

                }
                catch (Exception)
                {
                }
            }
        }
        
        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            uint v =(uint) p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min);

            if (charid2ptr.Show(ref v, "Unicode to charid for " + ((char)(listBox1.SelectedIndex + p.header.charmap_min)).ToString()))
            {
                p.charmap[listBox1.SelectedIndex] = v;
                listBox1.Items[listBox1.SelectedIndex] = GetStr(listBox1.SelectedIndex);
            }
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            uint v = p.charptr[(uint)p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min)];

            if (charid2ptr.Show(ref v, "Charid info for " + ((char)(listBox1.SelectedIndex + p.header.charmap_min)).ToString()))
            {
                p.charptr[listBox1.SelectedIndex] = v;
                listBox1.Items[listBox1.SelectedIndex] = GetStr(listBox1.SelectedIndex);
            }
        }

        private void dupplicateCharactersToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string rv = "";
            if (text2box.Show(ref rv, "List of characters to duplicate") && rv.Length != 0)
            {
                uint charptr_base= p.header.charptr_len;
                p.header.charptr_len+=(uint)rv.Length;
                Array.Resize<uint>(ref p.charptr, (int)p.header.charptr_len);
                int extra_fontdata = 0;
                for (int i = 0; i < rv.Length; i++)
                {
                    extra_fontdata += p.GetLen(p.UnicodeToCharId(rv[i]))+400;
                }
                int dst = p.fontdata.Length;
                Array.Resize<byte>(ref p.fontdata, p.fontdata.Length+extra_fontdata);

                for (int i = 0; i < rv.Length; i++)
                {
                    uint src = p.charptr[p.UnicodeToCharId(rv[i])]*4;
                    int l = p.GetLen(p.UnicodeToCharId(rv[i])) + 400;
                    p.charptr[charptr_base+i] = (uint)dst/4;
                    if (0!=(dst & 3))
                        throw new Exception("LOLOMG");
                    for (; l > 0; src++, dst++,l--)
                    {
                        p.fontdata[dst] = p.fontdata[src];
                    }
                }

                for (int i = 0; i < rv.Length; i++)
                {
                    p.charmap[(uint)rv[i]-p.header.charmap_min] = charptr_base + (uint)i;
                }
            }
        }

        private void fixSpacewidth1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pspGlyph g = p.GetGlyph(p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min));
            uint new_adv = (g.width) * 4 +3;

            int p1 = -1;
            while(p1==-1)
                p1=p.FindAdvance(new_adv++);

            //Write the advance index
            uint bit=g.advace_index;
            p.SetV(p.fontdata, ref bit, (uint)p1, 8);
            g = p.GetGlyph(p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min));
            
            bit = g.extra_0_ptr + 8 * 8;
            uint extrawidth = g.width + 2;
            uint p2 = (extrawidth * 16) & 255;
            uint p3 = (extrawidth * 16) >> 8;
            p.SetV(p.fontdata, ref bit, (uint)p2, 8);
            p.SetV(p.fontdata, ref bit, (uint)p3, 8);

           // MessageBox.Show("New Advance " + g.advance/4.0f);
            listBox1.SelectedIndex = listBox1.SelectedIndex;

        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            pspFont.SaveFont(font, "c:\\jpn0_new.pgf");
        }

        private void pictureBox1_DoubleClick(object sender, EventArgs e)
        {
            if (SelectedGlyph != null)
            {
                SelectedGlyph.bitmap = VisualEdit.show(SelectedGlyph.bitmap);
                // p.SetBMP(p.UnicodeToCharId(listBox1.SelectedIndex + p.header.charmap_min),fntimg);
                pictureBox1.Invalidate();
            }
        }

       
    }
}