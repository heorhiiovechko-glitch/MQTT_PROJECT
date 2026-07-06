using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Versatile.Common;

namespace VersatileEncrypt1
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
            txtdecrypt.Text = common.encrypt(txtencrypt.Text);
        }

        private void btnconvert_Click(object sender, EventArgs e)
        {
            txtdecrypt.Text = common.encrypt(txtencrypt.Text);
        }
    }
}
