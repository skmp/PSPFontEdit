using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace PSPFont
{
    public partial class text2box : Form
    {
        bool ret;
        public text2box()
        {
            InitializeComponent();
        }
        public static bool Show(ref string v, string txt)
        {
            text2box m = new text2box();
            m.Text = txt;
            m.textBox1.Text = v.ToString();

            m.ShowDialog();
            if (m.ret)
            {
                v = m.textBox1.Text;
            }
            return m.ret;
        }

        private void button1_Click_1(object sender, EventArgs e)
        {
  
            ret = true;
            this.Close();
        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            ret = false;
            this.Close();
        }
    }
}