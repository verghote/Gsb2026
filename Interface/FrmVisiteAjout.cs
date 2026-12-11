using Metier;

namespace Interface {
    public partial class FrmVisiteAjout : FrmBase {
        public FrmVisiteAjout(Session uneSession) : base(uneSession) {
            InitializeComponent();
        }

        #region Procédures événementielles

        private void FrmVisiteAjout_Load(object sender, EventArgs e) {
            this.lblTitre.Text = "Enregistrer un nouveau rendez-vous";
        }

        #endregion

        #region Procédures

        #endregion
    }
}
