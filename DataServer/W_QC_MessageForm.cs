using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace DataServer.Machine
{
    public partial class W_QC_MessageForm : MetroFramework.Forms.MetroForm  //Form
    {
        public DataTable qcformdatatable;    
        public W_QC_MessageForm()
        {
            InitializeComponent();            
        }

        private void W_QC_MessageForm_Load(object sender, EventArgs e)
        {
            metroTile1.BackColor = Color.Pink;
           // metroTile1.UseTileImage = false;
            metroTile2.BackColor = Color.Yellow;
            metroTile3.BackColor = Color.LightGreen;
            data(qcformdatatable);
            label11.Text = "Quality Control Analysis";
            label15.Text = DateTime.Now .ToString();//("dd:MM:yyyy:HH:mm:ss");
        }
        public void data(DataTable dt)
        {
            try
            {
               
               // dt = Util.getDT("Select * from mac_observation  WHERE labno='10009099' ;");
                DataTable dm = dt;
                if (dm.Rows.Count > 0)
                {
                    label2.DataBindings.Add("Text", dm, "labno");
                    label3.DataBindings.Add("Text", dm, "machine_id");
                    label4.DataBindings.Add("Text", dm, "parametername");
                    label5.DataBindings.Add("Text", dm, "QCStatus");
                    label6.DataBindings.Add("Text", dm, "RuleName");
                    
                    //label2.DataBindings.Add("Text", dm, "LabNo");
                    //label3.DataBindings.Add("Text", dm, "Machine_Id");
                    //label4.DataBindings.Add("Text", dm, "Machine_ParamID");
                    //label5.DataBindings.Add("Text", dm, "Reading");
                                                         
                    dataRepeater1.Visible = true;
                    dataRepeater1.DataSource = dm;
                }              
            }
            catch(Exception ravipratap)
            {
                GlobalData.DisplayDataReading("PopWindowsError:" + ravipratap.Message);
            }
        }

        private void dataRepeater1_CurrentItemIndexChanged(object sender, EventArgs e)
        {

        }

        private void dataRepeater1_DrawItem(object sender, Microsoft.VisualBasic.PowerPacks.DataRepeaterItemEventArgs e)
        {
            if (e.DataRepeaterItem.Controls["label5"].Text ==  "Fail")
            {
                e.DataRepeaterItem.BackColor = Color.Pink;
               // e.DataRepeaterItem.Controls["label5"].BackColor = Color.Red;
            }
            else if (e.DataRepeaterItem.Controls["label5"].Text == "Warn")
            {
                e.DataRepeaterItem.BackColor = Color.Yellow;               
            }
            else if (e.DataRepeaterItem.Controls["label5"].Text == "Pass")
            {
                e.DataRepeaterItem.BackColor = Color.LightGreen;                
            }
            else
            {
                e.DataRepeaterItem.BackColor = Color.White;           
            }
        }
    }
}
