namespace win_Machine
{
    partial class Admin_Login
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.menuStrip1 = new System.Windows.Forms.MenuStrip();
            this.machineToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.newMachineToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.createParamToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.aDDParamToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.bookingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.readingToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.syncDataToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.pendingDataToolStripMenuItem = new System.Windows.Forms.ToolStripMenuItem();
            this.dataGridView1 = new System.Windows.Forms.DataGridView();
            this.dataGridView2 = new System.Windows.Forms.DataGridView();
            this.menuStrip1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView2)).BeginInit();
            this.SuspendLayout();
            // 
            // menuStrip1
            // 
            this.menuStrip1.GripMargin = new System.Windows.Forms.Padding(2, 2, 0, 2);
            this.menuStrip1.ImageScalingSize = new System.Drawing.Size(24, 24);
            this.menuStrip1.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.machineToolStripMenuItem,
            this.bookingToolStripMenuItem,
            this.readingToolStripMenuItem});
            this.menuStrip1.Location = new System.Drawing.Point(0, 0);
            this.menuStrip1.Name = "menuStrip1";
            this.menuStrip1.Size = new System.Drawing.Size(1323, 33);
            this.menuStrip1.TabIndex = 0;
            this.menuStrip1.Text = "menuStrip1";
            // 
            // machineToolStripMenuItem
            // 
            this.machineToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.newMachineToolStripMenuItem,
            this.createParamToolStripMenuItem,
            this.aDDParamToolStripMenuItem});
            this.machineToolStripMenuItem.Name = "machineToolStripMenuItem";
            this.machineToolStripMenuItem.Size = new System.Drawing.Size(94, 29);
            this.machineToolStripMenuItem.Text = "Machine";
            // 
            // newMachineToolStripMenuItem
            // 
            this.newMachineToolStripMenuItem.Name = "newMachineToolStripMenuItem";
            this.newMachineToolStripMenuItem.Size = new System.Drawing.Size(270, 34);
            this.newMachineToolStripMenuItem.Text = "New Machine";
            this.newMachineToolStripMenuItem.Click += new System.EventHandler(this.newMachineToolStripMenuItem_Click);
            // 
            // createParamToolStripMenuItem
            // 
            this.createParamToolStripMenuItem.Name = "createParamToolStripMenuItem";
            this.createParamToolStripMenuItem.Size = new System.Drawing.Size(270, 34);
            this.createParamToolStripMenuItem.Text = "Create Param";
            this.createParamToolStripMenuItem.Click += new System.EventHandler(this.createParamToolStripMenuItem_Click);
            // 
            // aDDParamToolStripMenuItem
            // 
            this.aDDParamToolStripMenuItem.Name = "aDDParamToolStripMenuItem";
            this.aDDParamToolStripMenuItem.Size = new System.Drawing.Size(270, 34);
            this.aDDParamToolStripMenuItem.Text = "Add-Param";
            // 
            // bookingToolStripMenuItem
            // 
            this.bookingToolStripMenuItem.Name = "bookingToolStripMenuItem";
            this.bookingToolStripMenuItem.Size = new System.Drawing.Size(94, 29);
            this.bookingToolStripMenuItem.Text = "Booking";
            // 
            // readingToolStripMenuItem
            // 
            this.readingToolStripMenuItem.DropDownItems.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.syncDataToolStripMenuItem,
            this.pendingDataToolStripMenuItem});
            this.readingToolStripMenuItem.Name = "readingToolStripMenuItem";
            this.readingToolStripMenuItem.Size = new System.Drawing.Size(92, 29);
            this.readingToolStripMenuItem.Text = "Reading";
            // 
            // syncDataToolStripMenuItem
            // 
            this.syncDataToolStripMenuItem.Name = "syncDataToolStripMenuItem";
            this.syncDataToolStripMenuItem.Size = new System.Drawing.Size(270, 34);
            this.syncDataToolStripMenuItem.Text = "SyncData";
            // 
            // pendingDataToolStripMenuItem
            // 
            this.pendingDataToolStripMenuItem.Name = "pendingDataToolStripMenuItem";
            this.pendingDataToolStripMenuItem.Size = new System.Drawing.Size(270, 34);
            this.pendingDataToolStripMenuItem.Text = "Pending data";
            // 
            // dataGridView1
            // 
            this.dataGridView1.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView1.Location = new System.Drawing.Point(431, 57);
            this.dataGridView1.Name = "dataGridView1";
            this.dataGridView1.RowHeadersWidth = 62;
            this.dataGridView1.RowTemplate.Height = 28;
            this.dataGridView1.Size = new System.Drawing.Size(880, 538);
            this.dataGridView1.TabIndex = 1;
            // 
            // dataGridView2
            // 
            this.dataGridView2.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView2.Location = new System.Drawing.Point(13, 57);
            this.dataGridView2.Name = "dataGridView2";
            this.dataGridView2.RowHeadersWidth = 62;
            this.dataGridView2.RowTemplate.Height = 28;
            this.dataGridView2.Size = new System.Drawing.Size(393, 538);
            this.dataGridView2.TabIndex = 2;
            // 
            // Admin_Login
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1323, 607);
            this.Controls.Add(this.dataGridView2);
            this.Controls.Add(this.dataGridView1);
            this.Controls.Add(this.menuStrip1);
            this.MainMenuStrip = this.menuStrip1;
            this.Name = "Admin_Login";
            this.Text = "Admin_Login";
            this.menuStrip1.ResumeLayout(false);
            this.menuStrip1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView1)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView2)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.MenuStrip menuStrip1;
        private System.Windows.Forms.ToolStripMenuItem machineToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem newMachineToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem createParamToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem aDDParamToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem bookingToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem readingToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem syncDataToolStripMenuItem;
        private System.Windows.Forms.ToolStripMenuItem pendingDataToolStripMenuItem;
        private System.Windows.Forms.DataGridView dataGridView1;
        private System.Windows.Forms.DataGridView dataGridView2;
    }
}