namespace KDS_Thread.ThreadForm
{
    partial class frmDynamicReportGen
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(frmDynamicReportGen));
            this.pnlHeader = new System.Windows.Forms.Panel();
            this.lblSubtitle = new System.Windows.Forms.Label();
            this.lblTitle = new System.Windows.Forms.Label();
            this.pnlCard = new System.Windows.Forms.Panel();
            this.lblSeparator = new System.Windows.Forms.Label();
            this.lblReport = new System.Windows.Forms.Label();
            this.cmbReportList = new System.Windows.Forms.ComboBox();
            this.chkCountWise = new System.Windows.Forms.CheckBox();
            this.pnlHost = new System.Windows.Forms.Panel();
            this.pnlParams = new System.Windows.Forms.TableLayoutPanel();
            this.btnPreview = new System.Windows.Forms.Button();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.pnlHeader.SuspendLayout();
            this.pnlCard.SuspendLayout();
            this.pnlHost.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlHeader
            //
            this.pnlHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(98)))), ((int)(((byte)(155)))));
            this.pnlHeader.Controls.Add(this.lblSubtitle);
            this.pnlHeader.Controls.Add(this.lblTitle);
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(760, 72);
            this.pnlHeader.TabIndex = 0;
            //
            // lblSubtitle
            //
            this.lblSubtitle.AutoSize = true;
            this.lblSubtitle.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSubtitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(215)))), ((int)(((byte)(228)))), ((int)(((byte)(243)))));
            this.lblSubtitle.Location = new System.Drawing.Point(26, 43);
            this.lblSubtitle.Name = "lblSubtitle";
            this.lblSubtitle.Size = new System.Drawing.Size(330, 20);
            this.lblSubtitle.TabIndex = 1;
            this.lblSubtitle.Text = "Choose a report and its filters, then click Preview.";
            //
            // lblTitle
            //
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTitle.ForeColor = System.Drawing.Color.White;
            this.lblTitle.Location = new System.Drawing.Point(22, 9);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(196, 32);
            this.lblTitle.TabIndex = 0;
            this.lblTitle.Text = "Summary Report";
            //
            // pnlCard
            //
            this.pnlCard.BackColor = System.Drawing.Color.White;
            this.pnlCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.pnlCard.Controls.Add(this.lblSeparator);
            this.pnlCard.Controls.Add(this.lblReport);
            this.pnlCard.Controls.Add(this.cmbReportList);
            this.pnlCard.Controls.Add(this.chkCountWise);
            this.pnlCard.Controls.Add(this.pnlHost);
            this.pnlCard.Location = new System.Drawing.Point(20, 90);
            this.pnlCard.Name = "pnlCard";
            this.pnlCard.Size = new System.Drawing.Size(720, 228);
            this.pnlCard.TabIndex = 1;
            //
            // lblSeparator
            //
            this.lblSeparator.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblSeparator.Location = new System.Drawing.Point(16, 90);
            this.lblSeparator.Name = "lblSeparator";
            this.lblSeparator.Size = new System.Drawing.Size(686, 2);
            this.lblSeparator.TabIndex = 2;
            //
            // lblReport
            //
            this.lblReport.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblReport.ForeColor = System.Drawing.SystemColors.ControlText;
            this.lblReport.Location = new System.Drawing.Point(16, 18);
            this.lblReport.Name = "lblReport";
            this.lblReport.Size = new System.Drawing.Size(110, 28);
            this.lblReport.TabIndex = 0;
            this.lblReport.Text = "Report :";
            this.lblReport.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // cmbReportList
            //
            this.cmbReportList.BackColor = System.Drawing.Color.GhostWhite;
            this.cmbReportList.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbReportList.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.cmbReportList.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbReportList.ForeColor = System.Drawing.SystemColors.ControlText;
            this.cmbReportList.FormattingEnabled = true;
            this.cmbReportList.Location = new System.Drawing.Point(132, 18);
            this.cmbReportList.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.cmbReportList.Name = "cmbReportList";
            this.cmbReportList.Size = new System.Drawing.Size(570, 28);
            this.cmbReportList.TabIndex = 1;
            this.cmbReportList.SelectedIndexChanged += new System.EventHandler(this.cmbReportList_SelectedIndexChanged);
            //
            // chkCountWise
            //
            this.chkCountWise.AutoSize = true;
            this.chkCountWise.Cursor = System.Windows.Forms.Cursors.Hand;
            this.chkCountWise.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkCountWise.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(98)))), ((int)(((byte)(155)))));
            this.chkCountWise.Location = new System.Drawing.Point(134, 54);
            this.chkCountWise.Name = "chkCountWise";
            this.chkCountWise.Size = new System.Drawing.Size(105, 24);
            this.chkCountWise.TabIndex = 4;
            this.chkCountWise.Text = "Count Wise";
            this.chkCountWise.UseVisualStyleBackColor = true;
            this.chkCountWise.CheckedChanged += new System.EventHandler(this.chkCountWise_CheckedChanged);
            //
            // pnlHost
            //
            this.pnlHost.Controls.Add(this.pnlParams);
            this.pnlHost.Location = new System.Drawing.Point(16, 102);
            this.pnlHost.Name = "pnlHost";
            this.pnlHost.Size = new System.Drawing.Size(686, 110);
            this.pnlHost.TabIndex = 3;
            //
            // pnlParams
            //
            this.pnlParams.AutoSize = true;
            this.pnlParams.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.pnlParams.ColumnCount = 4;
            this.pnlParams.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.pnlParams.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 233F));
            this.pnlParams.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 110F));
            this.pnlParams.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 233F));
            this.pnlParams.Location = new System.Drawing.Point(0, 0);
            this.pnlParams.Margin = new System.Windows.Forms.Padding(0);
            this.pnlParams.Name = "pnlParams";
            this.pnlParams.RowCount = 1;
            this.pnlParams.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.pnlParams.Size = new System.Drawing.Size(686, 0);
            this.pnlParams.TabIndex = 0;
            //
            // btnPreview
            //
            this.btnPreview.BackColor = System.Drawing.Color.MintCream;
            this.btnPreview.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.btnPreview.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPreview.Image = global::KDS_Thread.Properties.Resources.print;
            this.btnPreview.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnPreview.Location = new System.Drawing.Point(233, 336);
            this.btnPreview.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnPreview.Name = "btnPreview";
            this.btnPreview.Size = new System.Drawing.Size(143, 44);
            this.btnPreview.TabIndex = 2;
            this.btnPreview.Text = "   Preview";
            this.btnPreview.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            this.btnPreview.UseVisualStyleBackColor = false;
            this.btnPreview.Click += new System.EventHandler(this.btnPreview_Click);
            //
            // btnRefresh
            //
            this.btnRefresh.BackColor = System.Drawing.Color.LavenderBlush;
            this.btnRefresh.FlatStyle = System.Windows.Forms.FlatStyle.Popup;
            this.btnRefresh.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRefresh.Image = global::KDS_Thread.Properties.Resources.refresh_icon;
            this.btnRefresh.ImageAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.btnRefresh.Location = new System.Drawing.Point(384, 336);
            this.btnRefresh.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(143, 44);
            this.btnRefresh.TabIndex = 3;
            this.btnRefresh.Text = " Refresh";
            this.btnRefresh.UseVisualStyleBackColor = false;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            //
            // frmDynamicReportGen
            //
            this.AcceptButton = this.btnPreview;
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.ClientSize = new System.Drawing.Size(760, 400);
            this.Controls.Add(this.btnRefresh);
            this.Controls.Add(this.btnPreview);
            this.Controls.Add(this.pnlCard);
            this.Controls.Add(this.pnlHeader);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.MaximizeBox = false;
            this.Name = "frmDynamicReportGen";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Summary Report";
            this.Load += new System.EventHandler(this.frmDynamicReportGen_Load);
            this.pnlHeader.ResumeLayout(false);
            this.pnlHeader.PerformLayout();
            this.pnlCard.ResumeLayout(false);
            this.pnlCard.PerformLayout();
            this.pnlHost.ResumeLayout(false);
            this.pnlHost.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlHeader;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblSubtitle;
        private System.Windows.Forms.Panel pnlCard;
        private System.Windows.Forms.Label lblSeparator;
        private System.Windows.Forms.Label lblReport;
        private System.Windows.Forms.ComboBox cmbReportList;
        private System.Windows.Forms.CheckBox chkCountWise;
        private System.Windows.Forms.Panel pnlHost;
        private System.Windows.Forms.TableLayoutPanel pnlParams;
        private System.Windows.Forms.Button btnPreview;
        private System.Windows.Forms.Button btnRefresh;
    }
}
