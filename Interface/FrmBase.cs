using Metier;

namespace Interface
{
    public partial class FrmBase : Form
    {
        // Session en cours : contient les données de l'utilisateur connecté et les données nécessaires à l'application
        // null! : indique que la variable sera initialisée avant son utilisation, même si le constructeur par défaut ne l'initialise pas (injection de dépendance dans les formulaires secondaires)
        protected Session session = null!;

        // Constructeur par défaut pour le concepteur de formulaire
        protected FrmBase()
        {
            InitializeComponent();
        }

        // contructeur pour les formulaires secondaires, qui nécessite une session en paramètre (injection de dépendance)
        protected FrmBase(Session uneSession)
        {
            InitializeComponent();
            session = uneSession;
        }

        #region Procédures événementielles

        // <summary>
        /// Événement déclenché lors du chargement du formulaire.
        /// </summary>
        private void FrmBase_Load(object sender, EventArgs e)
        {
            parametrerComposant();
        }

        private void FrmBase_FormClosed(object sender, FormClosedEventArgs e)
        {
            // s'il ne reste qu'un formulaire en mémoire, cela signifie que l'utilisateur a fermé l'application
            // il faut alors quitter le thread de l'application pour éviter que le formulaire parent reste ouvert en arrière-plan

        }

        private void ficheMédicamentToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmMedicament(session));
        }

        private void programmerRendezVous_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmVisiteAjout(session));
        }

        private void modifierRendezVous_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmVisiteModification(session));
        }

        private void imprimerRendezvous_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmVisiteImpression(session));
        }

        private void enregistrerBilan_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmVisiteBilan(session));
        }

        private void consulterVisite_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmVisiteConsultation(session));
        }

        private void listePraticien_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmPraticienListe(session));
        }

        private void nouveauPraticien_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmPraticienAjout(session));
        }

        private void modifierPraticien_Click(object sender, EventArgs e)
        {
            // ouvrirFormulaire(new FrmPraticienModification(session));
        }

        #endregion

        #region Procédures

        // <summary>
        /// Ouvre un formulaire secondaire 
        /// </summary>
        private void ouvrirFormulaire(Form frm)
        {
           
        }

        private void parametrerComposant()
        {
            Text = "Laboratoire pharmaceutique Galaxy-Swiss Bourdin - Gestion des visites";
            this.Icon = Properties.Resources.iconeGSB;
            KeyPreview = true;
            // Supprimer les marges d'images des ToolStripMenuItem pour un rendu plus épuré
            supprimerImageMargin();

            if (!DesignMode)
            {
                lblVisiteur.Text = session!.NomVisiteur;

                // Taille minimale fixe
                this.MinimumSize = new Size(1400, 1000);
                this.MaximumSize = new Size(1400, 1000); // Empêche le redimensionnement
                this.FormBorderStyle = FormBorderStyle.FixedSingle;
                this.MaximizeBox = false;

                // Centrer sur l'écran
                Screen screen = Screen.FromControl(this);
                this.StartPosition = FormStartPosition.Manual;
                this.Location = new Point(
                    screen.WorkingArea.Left + (screen.WorkingArea.Width - this.Width) / 2,
                    screen.WorkingArea.Top + (screen.WorkingArea.Height - this.Height) / 2
                );

                // Activation / désactivation des menus selon la session

                // Modification des rendez-vous uniquement si des visites futures existent.

                // Enregistrement des bilans uniquement si des visites passées sans bilan existent.

                // Consultation des visites activée si au moins une visite est présente.
            }
        }

        private void supprimerImageMargin()
        {
            foreach (ToolStripMenuItem menu in menuStrip1.Items)
            {
                supprimerImageMarginRecursive(menu);
            }
        }

        private void supprimerImageMarginRecursive(ToolStripMenuItem menu)
        {
            if (menu.DropDown is ToolStripDropDownMenu dropDown)
            {
                dropDown.ShowImageMargin = false;     // supprime la colonne grise
            }

            foreach (ToolStripItem item in menu.DropDownItems)
            {
                if (item is ToolStripMenuItem sousMenu)
                {
                    supprimerImageMarginRecursive(sousMenu);
                }
            }
        }

        #endregion

    }
}
