namespace PatsPokerPal
{
    partial class frmSuitShoot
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmSuitShoot));
            this.pictureBox2 = new System.Windows.Forms.PictureBox();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox2)).BeginInit();
            this.SuspendLayout();
            // 
            // pictureBox2
            // 
            this.pictureBox2.BackColor = System.Drawing.Color.Transparent;
            this.pictureBox2.Image = ((System.Drawing.Image)(resources.GetObject("pictureBox2.Image")));
            this.pictureBox2.Location = new System.Drawing.Point(-1, -1);
            this.pictureBox2.Name = "pictureBox2";
            this.pictureBox2.Size = new System.Drawing.Size(300, 60);
            this.pictureBox2.SizeMode = System.Windows.Forms.PictureBoxSizeMode.AutoSize;
            this.pictureBox2.TabIndex = 71;
            this.pictureBox2.TabStop = false;
            this.pictureBox2.Visible = false;
            // 
            // frmSuitShoot
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Black;
            this.ClientSize = new System.Drawing.Size(294, 374);
            this.Controls.Add(this.pictureBox2);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "frmSuitShoot";
            this.Text = "SuitShoot";
            this.Load += new System.EventHandler(this.frmSuitShoot_Load);
            this.MouseUp += new System.Windows.Forms.MouseEventHandler(this.frmSuitShoot_MouseUp);
            this.Paint += new System.Windows.Forms.PaintEventHandler(this.frmSuitShoot_Paint);
            this.Shown += new System.EventHandler(this.frmSuitShoot_Shown);
            this.MouseDown += new System.Windows.Forms.MouseEventHandler(this.frmSuitShoot_MouseDown);
            this.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.frmSuitShoot_KeyPress);
            this.KeyUp += new System.Windows.Forms.KeyEventHandler(this.frmSuitShoot_KeyUp);
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.frmSuitShoot_FormClosing);
            this.MouseMove += new System.Windows.Forms.MouseEventHandler(this.frmSuitShoot_MouseMove);
            this.KeyDown += new System.Windows.Forms.KeyEventHandler(this.frmSuitShoot_KeyDown);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox2)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PictureBox pictureBox2;
    }
}