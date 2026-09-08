using System.Windows.Forms;

namespace Zenbeau_Injector
{
    partial class Form1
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form1));
            this.btnInject = new System.Windows.Forms.Button();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.txtFilePath = new System.Windows.Forms.TextBox();
            this.cmbProcesses = new System.Windows.Forms.ComboBox();
            this.label_processes = new System.Windows.Forms.Label();
            this.label_path = new System.Windows.Forms.Label();
            this.btnRefresh = new System.Windows.Forms.Button();
            this.chkWatchProcess = new System.Windows.Forms.CheckBox();
            this.lblWatchStatus = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // btnInject
            // 
            this.btnInject.BackColor = System.Drawing.Color.LightGray;
            this.btnInject.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F);
            this.btnInject.Location = new System.Drawing.Point(1094, 44);
            this.btnInject.Name = "btnInject";
            this.btnInject.Size = new System.Drawing.Size(156, 89);
            this.btnInject.TabIndex = 0;
            this.btnInject.Text = "Inject";
            this.btnInject.UseVisualStyleBackColor = true;
            this.btnInject.Click += new System.EventHandler(this.btnInject_Click);
            // 
            // btnBrowse
            // 
            this.btnBrowse.BackColor = System.Drawing.Color.LightGray;
            this.btnBrowse.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBrowse.Location = new System.Drawing.Point(780, 44);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(244, 89);
            this.btnBrowse.TabIndex = 1;
            this.btnBrowse.Text = "Browse File";
            this.btnBrowse.UseVisualStyleBackColor = true;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);
            // 
            // txtFilePath
            // 
            this.txtFilePath.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtFilePath.Location = new System.Drawing.Point(284, 191);
            this.txtFilePath.Name = "txtFilePath";
            this.txtFilePath.ReadOnly = true;
            this.txtFilePath.Size = new System.Drawing.Size(1345, 44);
            this.txtFilePath.TabIndex = 2;
            // 
            // cmbProcesses
            // 
            this.cmbProcesses.AutoCompleteMode = System.Windows.Forms.AutoCompleteMode.SuggestAppend;
            this.cmbProcesses.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cmbProcesses.FormattingEnabled = true;
            this.cmbProcesses.Location = new System.Drawing.Point(386, 327);
            this.cmbProcesses.Name = "cmbProcesses";
            this.cmbProcesses.Size = new System.Drawing.Size(1242, 45);
            this.cmbProcesses.TabIndex = 3;
            this.cmbProcesses.DropDown += new System.EventHandler(this.cmbProcesses_DropDown);
            this.cmbProcesses.MouseDown += new System.Windows.Forms.MouseEventHandler(this.cmbProcesses_MouseDown);
            // 
            // label_processes
            // 
            this.label_processes.AutoSize = true;
            this.label_processes.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_processes.Location = new System.Drawing.Point(92, 327);
            this.label_processes.Name = "label_processes";
            this.label_processes.Size = new System.Drawing.Size(283, 44);
            this.label_processes.TabIndex = 4;
            this.label_processes.Text = "Select Process:";
            // 
            // label_path
            // 
            this.label_path.AutoSize = true;
            this.label_path.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_path.Location = new System.Drawing.Point(92, 191);
            this.label_path.Name = "label_path";
            this.label_path.Size = new System.Drawing.Size(180, 44);
            this.label_path.TabIndex = 5;
            this.label_path.Text = "File Path:";
            // 
            // btnRefresh
            // 
            this.btnRefresh.BackColor = System.Drawing.Color.LightGray;
            this.btnRefresh.Font = new System.Drawing.Font("Microsoft Sans Serif", 14.14286F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRefresh.Location = new System.Drawing.Point(190, 44);
            this.btnRefresh.Name = "btnRefresh";
            this.btnRefresh.Size = new System.Drawing.Size(393, 89);
            this.btnRefresh.TabIndex = 6;
            this.btnRefresh.Text = "Refresh Process List";
            this.btnRefresh.UseVisualStyleBackColor = true;
            this.btnRefresh.Click += new System.EventHandler(this.btnRefresh_Click);
            // 
            // chkWatchProcess
            // 
            this.chkWatchProcess.AutoSize = true;
            this.chkWatchProcess.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.chkWatchProcess.Location = new System.Drawing.Point(386, 396);
            this.chkWatchProcess.Name = "chkWatchProcess";
            this.chkWatchProcess.Size = new System.Drawing.Size(366, 41);
            this.chkWatchProcess.TabIndex = 7;
            this.chkWatchProcess.Text = "Watch favorite process";
            this.chkWatchProcess.UseVisualStyleBackColor = true;
            // 
            // lblWatchStatus
            // 
            this.lblWatchStatus.AutoSize = true;
            this.lblWatchStatus.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblWatchStatus.ForeColor = System.Drawing.Color.White;
            this.lblWatchStatus.Location = new System.Drawing.Point(386, 456);
            this.lblWatchStatus.Name = "lblWatchStatus";
            this.lblWatchStatus.Size = new System.Drawing.Size(287, 36);
            this.lblWatchStatus.TabIndex = 8;
            this.lblWatchStatus.Text = "Watch status: Disabled";
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(12F, 25F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Teal;
            this.ClientSize = new System.Drawing.Size(1782, 777);
            this.Controls.Add(this.btnRefresh);
            this.Controls.Add(this.chkWatchProcess);
            this.Controls.Add(this.lblWatchStatus);
            this.Controls.Add(this.label_path);
            this.Controls.Add(this.label_processes);
            this.Controls.Add(this.cmbProcesses);
            this.Controls.Add(this.txtFilePath);
            this.Controls.Add(this.btnBrowse);
            this.Controls.Add(this.btnInject);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "Form1";
            this.Text = "Zenbeau\'s Injector";
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Button btnInject;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.TextBox txtFilePath;
        private System.Windows.Forms.ComboBox cmbProcesses;
        private System.Windows.Forms.Label label_processes;
        private Label label_path;
        private Button btnRefresh;
        private CheckBox chkWatchProcess;
        private Label lblWatchStatus;
    }
}

