namespace Aetherbound
{
    partial class GameForm
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing) { if(components != null) components.Dispose(); ReleaseGameResources(); }
            base.Dispose(disposing);
        }
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            this.SuspendLayout();
            // 
            // GameForm
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(14)))), ((int)(((byte)(22)))), ((int)(((byte)(33)))));
            this.ClientSize = new System.Drawing.Size(995, 630);
            this.MinimumSize = new System.Drawing.Size(800, 590);
            this.Name = "GameForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Aetherbound: Cahaya Terakhir | V7Group";
            this.Load += new System.EventHandler(this.GameForm_Load);
            this.ResumeLayout(false);

        }
    }
}
