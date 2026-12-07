namespace city_toon
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            panel1 = new Panel();
            trk_zoom = new TrackBar();
            btn_follow = new CheckBox();
            ((System.ComponentModel.ISupportInitialize)trk_zoom).BeginInit();
            SuspendLayout();
            // 
            // panel1
            // 
            panel1.BackColor = SystemColors.ControlLight;
            panel1.Location = new Point(29, 11);
            panel1.Margin = new Padding(2);
            panel1.Name = "panel1";
            panel1.Size = new Size(1144, 727);
            panel1.TabIndex = 0;
            panel1.Paint += panel1_Paint;
            // 
            // trk_zoom
            // 
            trk_zoom.Minimum = 5;
            trk_zoom.Maximum = 30;
            trk_zoom.BackColor = SystemColors.Control;
            trk_zoom.Location = new Point(169, 743);
            trk_zoom.Name = "trk_zoom";
            trk_zoom.Size = new Size(290, 56);
            trk_zoom.TabIndex = 1;
            // 
            // btn_follow
            // 
            btn_follow.AutoSize = true;
            btn_follow.BackColor = SystemColors.Control;
            btn_follow.Checked = true;
            btn_follow.CheckState = CheckState.Checked;
            btn_follow.Cursor = Cursors.Hand;
            btn_follow.Location = new Point(29, 743);
            btn_follow.Name = "btn_follow";
            btn_follow.Size = new Size(102, 24);
            btn_follow.TabIndex = 0;
            btn_follow.Text = "Follow Bus";
            btn_follow.TextAlign = ContentAlignment.TopRight;
            btn_follow.UseVisualStyleBackColor = false;
            btn_follow.CheckedChanged += btn_follow_CheckedChanged;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1184, 831);
            Controls.Add(btn_follow);
            Controls.Add(trk_zoom);
            Controls.Add(panel1);
            Margin = new Padding(2);
            MaximizeBox = false;
            Name = "Form1";
            Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)trk_zoom).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        protected internal Panel panel1;
        private CheckBox btn_follow;
        private TrackBar trk_zoom;
    }
}
