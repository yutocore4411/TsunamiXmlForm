namespace TsunamiXmlForm
{
    sealed partial class MainWindow
    {
        /// <summary>
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージ リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows フォーム デザイナーで生成されたコード

        /// <summary>
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            this.pictureBox_Screen = new System.Windows.Forms.PictureBox();
            this.numericUpDown_Page = new System.Windows.Forms.NumericUpDown();
            this.label_MaxPage = new System.Windows.Forms.Label();
            this.label_DateTime = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox_Screen)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_Page)).BeginInit();
            this.SuspendLayout();
            // 
            // pictureBox_Screen
            // 
            this.pictureBox_Screen.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pictureBox_Screen.Location = new System.Drawing.Point(0, 0);
            this.pictureBox_Screen.Margin = new System.Windows.Forms.Padding(0);
            this.pictureBox_Screen.Name = "pictureBox_Screen";
            this.pictureBox_Screen.Size = new System.Drawing.Size(624, 321);
            this.pictureBox_Screen.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pictureBox_Screen.TabIndex = 0;
            this.pictureBox_Screen.TabStop = false;
            // 
            // numericUpDown_Page
            // 
            this.numericUpDown_Page.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.numericUpDown_Page.Location = new System.Drawing.Point(555, 290);
            this.numericUpDown_Page.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numericUpDown_Page.Name = "numericUpDown_Page";
            this.numericUpDown_Page.Size = new System.Drawing.Size(32, 23);
            this.numericUpDown_Page.TabIndex = 1;
            this.numericUpDown_Page.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numericUpDown_Page.ValueChanged += new System.EventHandler(this.numericUpDown_ValueChanged);
            // 
            // label_MaxPage
            // 
            this.label_MaxPage.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.label_MaxPage.AutoSize = true;
            this.label_MaxPage.Location = new System.Drawing.Point(588, 292);
            this.label_MaxPage.Name = "label_MaxPage";
            this.label_MaxPage.Size = new System.Drawing.Size(18, 15);
            this.label_MaxPage.TabIndex = 2;
            this.label_MaxPage.Text = "/1";
            // 
            // label_DateTime
            // 
            this.label_DateTime.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.label_DateTime.AutoSize = true;
            this.label_DateTime.Location = new System.Drawing.Point(505, 292);
            this.label_DateTime.Name = "label_DateTime";
            this.label_DateTime.Size = new System.Drawing.Size(34, 15);
            this.label_DateTime.TabIndex = 3;
            this.label_DateTime.Text = "00:00";
            // 
            // MainWindow
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(624, 321);
            this.Controls.Add(this.label_DateTime);
            this.Controls.Add(this.label_MaxPage);
            this.Controls.Add(this.numericUpDown_Page);
            this.Controls.Add(this.pictureBox_Screen);
            this.Font = new System.Drawing.Font("Yu Gothic UI", 9F);
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.Name = "MainWindow";
            this.Text = "津波情報";
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox_Screen)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_Page)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.PictureBox pictureBox_Screen;
        private System.Windows.Forms.NumericUpDown numericUpDown_Page;
        private System.Windows.Forms.Label label_MaxPage;
        private System.Windows.Forms.Label label_DateTime;
    }
}

