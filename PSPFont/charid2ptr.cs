using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace PSPFont
{
    public partial class charid2ptr : Form
    {
        bool ret;
        public charid2ptr()
        {
            InitializeComponent();
        }
        public static bool Show(ref uint v,string txt)
        {
            charid2ptr m = new charid2ptr();
            m.Text = txt;
            m.textBox1.Text = v.ToString();
            
            m.ShowDialog();
            if (m.ret)
            {
                v = uint.Parse(m.textBox1.Text);
            }
            return m.ret;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                uint.Parse(textBox1.Text);
            }
            catch (Exception ex)
            {
                return;
            }
            ret = true;
            this.Close();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            ret = false;
            this.Close();
        }
    }
}