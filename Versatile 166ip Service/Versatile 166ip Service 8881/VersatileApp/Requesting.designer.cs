namespace VersatileApp
{
    partial class Requesting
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
            this.folderBrowserDialog1 = new System.Windows.Forms.FolderBrowserDialog();
            this.button2 = new System.Windows.Forms.Button();
            this.label9 = new System.Windows.Forms.Label();
            this.label8 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.txtIC4 = new System.Windows.Forms.TextBox();
            this.txtIC3 = new System.Windows.Forms.TextBox();
            this.txtIC2 = new System.Windows.Forms.TextBox();
            this.txtIC1 = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            // 
            // button2
            // 
            this.button2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.button2.Location = new System.Drawing.Point(135, 66);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(137, 25);
            this.button2.TabIndex = 123;
            this.button2.Text = "Download key as file";
            this.button2.UseVisualStyleBackColor = true;
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // label9
            // 
            this.label9.AutoSize = true;
            this.label9.Location = new System.Drawing.Point(209, 35);
            this.label9.Name = "label9";
            this.label9.Size = new System.Drawing.Size(10, 13);
            this.label9.TabIndex = 132;
            this.label9.Text = "-";
           
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Location = new System.Drawing.Point(141, 35);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(10, 13);
            this.label8.TabIndex = 131;
            this.label8.Text = "-";
           
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(73, 35);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(10, 13);
            this.label7.TabIndex = 130;
            this.label7.Text = "-";
           
            // 
            // txtIC4
            // 
            this.txtIC4.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtIC4.Location = new System.Drawing.Point(224, 31);
            this.txtIC4.MaxLength = 4;
            this.txtIC4.Name = "txtIC4";
            this.txtIC4.Size = new System.Drawing.Size(48, 20);
            this.txtIC4.TabIndex = 129;
           
            // 
            // txtIC3
            // 
            this.txtIC3.BackColor = System.Drawing.SystemColors.Window;
            this.txtIC3.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtIC3.Location = new System.Drawing.Point(156, 31);
            this.txtIC3.MaxLength = 4;
            this.txtIC3.Name = "txtIC3";
            this.txtIC3.Size = new System.Drawing.Size(48, 20);
            this.txtIC3.TabIndex = 128;
            
            // 
            // txtIC2
            // 
            this.txtIC2.BackColor = System.Drawing.SystemColors.Window;
            this.txtIC2.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtIC2.Location = new System.Drawing.Point(88, 31);
            this.txtIC2.MaxLength = 4;
            this.txtIC2.Name = "txtIC2";
            this.txtIC2.Size = new System.Drawing.Size(48, 20);
            this.txtIC2.TabIndex = 127;
           
            // 
            // txtIC1
            // 
            this.txtIC1.BackColor = System.Drawing.SystemColors.Window;
            this.txtIC1.CharacterCasing = System.Windows.Forms.CharacterCasing.Upper;
            this.txtIC1.Location = new System.Drawing.Point(20, 32);
            this.txtIC1.MaxLength = 4;
            this.txtIC1.Name = "txtIC1";
            this.txtIC1.Size = new System.Drawing.Size(48, 20);
            this.txtIC1.TabIndex = 126;
           
            // 
            // Requesting
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Control;
            this.ClientSize = new System.Drawing.Size(282, 103);
            this.Controls.Add(this.label9);
            this.Controls.Add(this.label8);
            this.Controls.Add(this.label7);
            this.Controls.Add(this.txtIC4);
            this.Controls.Add(this.txtIC3);
            this.Controls.Add(this.txtIC2);
            this.Controls.Add(this.txtIC1);
            this.Controls.Add(this.button2);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "Requesting";
            this.ShowIcon = false;
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "System ID";
            this.Load += new System.EventHandler(this.Requesting_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.FolderBrowserDialog folderBrowserDialog1;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox txtIC4;
        private System.Windows.Forms.TextBox txtIC3;
        private System.Windows.Forms.TextBox txtIC2;
        private System.Windows.Forms.TextBox txtIC1;
      
    }
}