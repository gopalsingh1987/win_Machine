using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using DataServer;
namespace win_Machine
{
    public partial class Form1 : Form
    {
        private Assembly objAssembly;
        private Object obj;
        private Type type;
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            base.StartPosition = FormStartPosition.Manual;
            base.Location = new Point(Screen.PrimaryScreen.WorkingArea.Width - base.Width, Screen.PrimaryScreen.WorkingArea.Height - base.Height);


         //   this.ListClass();
        //    this.objAssembly = Assembly.Load("DataServer");
            GlobalData.txtInputSignal = this.txtInput;
            GlobalData.txtAsciiData = this.txtReading;

            TCP_Maglumi800 tm = new TCP_Maglumi800();
            tm.load();

            //    this.Callmachine(Util.getApp("Base_class"), "load");
            this.Text = Util.getApp("Machine") + Util.getApp("Suffix") + " : " + GlobalData.ComStatus;
            this.ni_Sync.Text = this.Text;
            base.ShowInTaskbar = false;
        }

        private void ListClass()
        {
            Assembly objAsm = Assembly.Load("DataServer");
            string filetype = AppDomain.CurrentDomain.BaseDirectory + "/Types.txt";
            if (File.Exists(filetype))
            {
                File.Delete(filetype);
            }
            StringBuilder sb = new StringBuilder();
            Type[] objtype = objAsm.GetTypes();
            for (int i = 0; i < objtype.Length; i++)
            {
                Type typefile = objtype[i];
                sb.AppendLine(typefile.ToString());
            }
            File.WriteAllText(filetype, sb.ToString());
        }


        private void Callmachine(string myclass, string mymethod)
        {
            try
            {
                this.type = this.objAssembly.GetType(myclass);
                this.obj = Activator.CreateInstance(this.type);
                if (mymethod == "load")
                {
                    MethodInfo meth = this.type.GetMethod(mymethod);
                    meth.Invoke(this.obj, null);
                }
                else
                {
                    this.obj = Activator.CreateInstance(this.type);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().ToString());
                Application.Exit();
            }
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            if (this.txtPassword.Text != "p@ssw0rd")
            {
                this.txtPassword.Text = "";
                this.txtPassword.Focus();
                if (this.ni_Sync != null)
                {
                    this.ni_Sync.BalloonTipTitle = this.Text;
                    this.ni_Sync.BalloonTipText = "Invalid Password.\nPlease Contact IT Administrator.";
                    this.ni_Sync.BalloonTipIcon = ToolTipIcon.Error;
                    this.ni_Sync.ShowBalloonTip(3000);
                }
                else
                {
                    MessageBox.Show("Invalid Password.\nPlease Contact IT Administrator.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Hand);
                }
            }
            else
            {
                if (this.ni_Sync != null)
                {
                    this.ni_Sync.Visible = false;
                    this.ni_Sync.Dispose();
                    this.ni_Sync = null;
                }
                Application.Exit();
            }
        }

        private void btnMinimize_Click(object sender, EventArgs e)
        {
            base.Visible = false;
            if (this.ni_Sync != null)
            {
                this.ni_Sync.BalloonTipTitle = this.Text;
                this.ni_Sync.BalloonTipText = "Application Minimized";
                this.ni_Sync.BalloonTipIcon = ToolTipIcon.Info;
                this.ni_Sync.ShowBalloonTip(3000);
            }
            else
            {
                MessageBox.Show("Application Minimized", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Asterisk);
            }
        }
       

        private void BtnRestrt_Click(object sender, EventArgs e)
        {

            base.FormClosing += delegate(object s, FormClosingEventArgs args)
            {
                Application.Restart();
            };
            base.Close();
        }

        private void ni_Sync_MouseClick_1(object sender, MouseEventArgs e)
        {
            base.Visible = true;
            base.Focus();
        }

        private void button1_Click(object sender, EventArgs e)
        {

            if (this.txtPassword.Text == "P@ssw0rd")
            {
                this.txtPassword.Text = "";
                this.txtPassword.Focus();

                Admin_Login ad = new Admin_Login();
                ad.ShowDialog();
            }
            else
            {
                MessageBox.Show("Invalid Password.\nPlease Contact IT Administrator.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Hand);
            }
            }
    }
}
