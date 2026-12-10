// ------------------------------------------
// Nom du fichier : Passerelle.cs
// Objet : classe Passerelle assurant l'alimentation des objets en mémoire (Version Étudiant sécurisée)
// Auteur : M. Verghote
// ------------------------------------------

using Metier;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace Donnee {
    /// <summary>
    /// Classe statique gérant la couche d'accès aux données (DAL).
    /// Assure le chargement des entités métier en mémoire et la configuration de la base de données.
    /// </summary>
    public static class Passerelle {
        /// <summary>
        /// Chaîne de connexion à la base de données, initialisée lors de la première connexion.
        /// </summary>
        private static string? _chaineConnexion;

        /// <summary>
        /// Récupère le modèle de chaîne de connexion depuis le fichier de configuration appsettings.json.
        /// </summary>
        /// <returns>La chaîne de connexion brute contenant les paramètres dynamiques.</returns>
        /// <exception cref="InvalidOperationException">Levée si la clé 'MaConnexionBdd' est absente ou vide.</exception>
        private static string ObtenirChaineConnexion() {
            // 1. Charger la configuration depuis appsettings.json
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .Build();

            // Récupération automatique depuis la section "ConnectionStrings"
            string? chaine = configuration.GetConnectionString("MaConnexionBdd");

            if (string.IsNullOrWhiteSpace(chaine)) {
                throw new InvalidOperationException("La chaîne de connexion 'MaConnexionBdd' est absente ou vide dans appsettings.json.");
            }

            return chaine;
        }

        /// <summary>
        /// Instancie et ouvre une nouvelle connexion à la base de données MySQL.
        /// </summary>
        /// <returns>Un objet MySqlConnection ouvert.</returns>
        /// <exception cref="InvalidOperationException">Levée si la chaîne de connexion n'a pas été initialisée.</exception>
        private static MySqlConnection ouvrirConnexion() {
            if (string.IsNullOrEmpty(_chaineConnexion)) {
                throw new InvalidOperationException("La chaîne de connexion n'a pas été initialisée. Veuillez vous connecter d'abord.");
            }
            MySqlConnection cnx = new MySqlConnection(_chaineConnexion);
            cnx.Open();
            return cnx;
        }

        /// <summary>
        /// Méthode de connexion à la base de données.
        /// Injecte dynamiquement les identifiants utilisateur et charge les données de session.
        /// </summary>
        /// <param name="login">Identifiant de connexion</param>
        /// <param name="mdp">Mot de passe</param>
        /// <returns>L'objet Session entièrement alimenté.</returns>
        public static Session ouvrirSession(string login, string mdp) {
            // Alimenter la chaîne de connexion en injectant dynamiquement les variables lues depuis le JSON
            _chaineConnexion = string.Format(ObtenirChaineConnexion(), login, mdp);

            using MySqlConnection cnx = ouvrirConnexion();
            return chargerDonneesSession(cnx);
        }

        /// <summary>
        /// Charge toutes les données nécessaires à une session.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>L'instance de la Session initialisée.</returns>
        public static Session chargerDonneesSession(MySqlConnection cnx) {
            string nomVisiteur = getNomVisiteur(cnx);

            List<Motif> lesMotifs = chargerLesMotifs(cnx);
            List<TypePraticien> lesTypesPraticien = chargerLesTypesPraticien(cnx);
            List<Specialite> lesSpecialites = chargerLesSpecialites(cnx);
            List<Famille> lesFamilles = chargerLesFamilles(cnx);
            List<Medicament> lesMedicaments = chargerLesMedicaments(cnx, lesFamilles);
            List<Ville> mesVilles = chargerMesVilles(cnx);
            List<Praticien> mesPraticiens = chargerMesPraticiens(cnx, lesTypesPraticien, lesSpecialites);
            List<Visite> mesVisites = chargerMesVisites(cnx, lesMotifs, mesPraticiens, lesMedicaments);

            chargerMesEchantillons(cnx, mesVisites, lesMedicaments);

            return new Session(
                nomVisiteur,
                lesMotifs,
                lesTypesPraticien,
                lesSpecialites,
                lesFamilles,
                lesMedicaments,
                mesVilles,
                mesPraticiens,
                mesVisites
            );
        }

        /// <summary>
        /// Récupère le nom du visiteur connecté à partir de la base de données.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>nomPrenom de la vue leVisiteur</returns>
        private static string getNomVisiteur(MySqlConnection cnx) {
            string sql = "SELECT nomPrenom FROM leVisiteur;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            object? result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value) {
                throw new InvalidOperationException("Aucun visiteur trouvé avec ces identifiants ou la vue 'leVisiteur' est vide.");
            }
            return (string)result;
        }

        /// <summary>
        /// Charge la liste des motifs depuis la base de données.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>Liste des motifs triés par libellé</returns>
        private static List<Motif> chargerLesMotifs(MySqlConnection cnx) {
            List<Motif> lesMotifs = new List<Motif>();
            string sql = "SELECT id, libelle FROM Motif ORDER BY libelle;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();
            while (curseur.Read()) {
                lesMotifs.Add(new Motif(curseur.GetInt32("id"), curseur.GetString("libelle")));
            }

            // Détection globale de l'absence de motifs
            if (lesMotifs.Count == 0) {
                throw new InvalidOperationException("La table des motifs de visite n'est pas alimentée.");
            }

            return lesMotifs;
        }

        /// <summary>
        /// Charge la liste des types de praticiens depuis la base de données.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>Liste des types de praticiens triés par libellé</returns>
        private static List<TypePraticien> chargerLesTypesPraticien(MySqlConnection cnx) {
            List<TypePraticien> lesTypes = new List<TypePraticien>();
            string sql = "SELECT id, libelle FROM TypePraticien ORDER BY libelle;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();
            while (curseur.Read()) {
                lesTypes.Add(new TypePraticien(curseur.GetString("id"), curseur.GetString("libelle")));
            }

            // Détection globale de l'absence de types de praticiens
            if (lesTypes.Count == 0) {
                throw new InvalidOperationException("La table des types de praticiens n'est pas alimentée.");
            }

            return lesTypes;
        }

        /// <summary>
        /// Charge la liste des spécialités depuis la base de données.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>Liste des spécialités triées par libellé</returns>
        private static List<Specialite> chargerLesSpecialites(MySqlConnection cnx) {
            List<Specialite> lesSpecialites = new List<Specialite>();
            string sql = "SELECT id, libelle FROM Specialite ORDER BY libelle;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();
            while (curseur.Read()) {
                lesSpecialites.Add(new Specialite(curseur.GetString("id"), curseur.GetString("libelle")));
            }
            // Détection globale de l'absence de spécialités 
            if (lesSpecialites.Count == 0) {
                throw new InvalidOperationException("La table des spécialités médicales n'est pas alimentée.");
            }
            return lesSpecialites;
        }

        /// <summary>
        /// Charge la liste des familles de médicaments depuis la base de données.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>Liste des familles triées par libellé</returns>
        private static List<Famille> chargerLesFamilles(MySqlConnection cnx) {
            List<Famille> lesFamilles = new();
            string sql = "SELECT id, libelle FROM Famille ORDER BY libelle;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();
            while (curseur.Read()) {
                string id = curseur.GetString("id");
                lesFamilles.Add(new Famille(id, curseur.GetString("libelle")));
            }
            // Détection globale de l'absence de familles 
            if (lesFamilles.Count == 0) {
                throw new InvalidOperationException("La table des familles de médicaments n'est pas alimentée.");
            }
            return lesFamilles;
        }

        /// <summary>
        /// Charge la liste des villes associées au visiteur.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <returns>Liste des villes : nom, codePostal</returns>
        private static List<Ville> chargerMesVilles(MySqlConnection cnx) {
            List<Ville> mesVilles = new List<Ville>();
            // À compléter  ou retourne une liste vide par défaut

            // Détection globale de l'absence de villes 
            if (mesVilles.Count == 0) {
                throw new InvalidOperationException("La table des villes n'est pas alimentée.");
            }
            return mesVilles;
        }

        /// <summary>
        /// Charge la liste des médicaments depuis la base de données avec vérification de l'alimentation de la table.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <param name="lesFamilles">Collection des familles déjà chargées</param>
        /// <returns>Liste des médicaments triés par nom</returns>
        /// <exception cref="InvalidOperationException">Levée si la table des médicaments n'est pas alimentée.</exception>
        private static List<Medicament> chargerLesMedicaments(MySqlConnection cnx, List<Famille> lesFamilles) {
            // Sécurité pédagogique : Vérification que les familles sont présentes
            if (lesFamilles == null || lesFamilles.Count == 0) {
                throw new InvalidOperationException("La table des familles de médicaments n'est pas alimentée.");
            }

            List<Medicament> lesMedicaments = new List<Medicament>();
            // À compléter 


            // Détection globale de l'absence de médicaments (message clair pour les étudiants)
            if (lesMedicaments.Count == 0) {
                throw new InvalidOperationException("La table des médicaments n'est pas alimentée.");
            }


            return new List<Medicament>();
        }

        /// <summary>
        /// Charge la liste des praticiens associés au visiteur.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <param name="lesTypes">Liste des types de praticien</param>
        /// <param name="lesSpecialites">Liste des spécialités</param>
        /// <returns>Liste des praticiens</returns>
        private static List<Praticien> chargerMesPraticiens(MySqlConnection cnx, List<TypePraticien> lesTypes, List<Specialite> lesSpecialites) {
            if (lesTypes == null || lesTypes.Count == 0) {
                throw new InvalidOperationException("La table des types de praticiens n'est pas alimentée.");
            }

            List<Praticien> mesPraticiens = new List<Praticien>();
            Dictionary<string, TypePraticien> types = lesTypes.ToDictionary(t => t.Id);
            Dictionary<string, Specialite> specialites = (lesSpecialites ?? new List<Specialite>()).ToDictionary(s => s.Id);

            string sql = "SELECT id, nom, prenom, rue, codePostal, ville, email, telephone, idType, idSpecialite FROM mespraticiens;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();

            int indexSpecialite = curseur.GetOrdinal("idSpecialite");

            while (curseur.Read()) {
                string idType = curseur.GetString("idType");
                if (!types.TryGetValue(idType, out TypePraticien? type)) {
                    throw new InvalidOperationException($"Type de praticien introuvable (ID : {idType}).");
                }

                Specialite? specialite = null;
                if (!curseur.IsDBNull(indexSpecialite)) {
                    string idSpe = curseur.GetString(indexSpecialite);
                    if (specialites.TryGetValue(idSpe, out Specialite? sp)) {
                        specialite = sp;
                    }
                }

                mesPraticiens.Add(new Praticien(
                    curseur.GetInt32("id"),
                    curseur.GetString("nom"),
                    curseur.GetString("prenom"),
                    curseur.GetString("rue"),
                    curseur.GetString("codePostal"),
                    curseur.GetString("ville"),
                    curseur.GetString("email"),
                    curseur.GetString("telephone"),
                    type,
                    specialite));
            }

            return mesPraticiens;
        }

        /// <summary>
        /// Charge la liste des visites associées au visiteur.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <param name="lesMotifs">Liste des motifs</param>
        /// <param name="lesPraticiens">Liste des praticiens</param>
        /// <param name="lesMedicaments">Liste des médicaments</param>
        /// <returns>Liste des visites</returns>
        private static List<Visite> chargerMesVisites(MySqlConnection cnx, List<Motif> lesMotifs, List<Praticien> lesPraticiens, List<Medicament> lesMedicaments) {
            if (lesMotifs == null || lesMotifs.Count == 0 || lesPraticiens == null || lesPraticiens.Count == 0) {
                throw new InvalidOperationException("Les tables de référence (motifs ou praticiens) ne sont pas alimentées.");
            }

            List<Visite> mesVisites = new List<Visite>();
            Dictionary<int, Motif> motifs = lesMotifs.ToDictionary(m => m.Id);
            Dictionary<int, Praticien> praticiens = lesPraticiens.ToDictionary(p => p.Id);
            Dictionary<string, Medicament> medicaments = (lesMedicaments ?? new List<Medicament>()).ToDictionary(m => m.Id);

            string sql = "SELECT id, dateEtHeure, idMotif, idPraticien, bilan, premierMedicament, secondMedicament FROM mesVisites;";
            using MySqlCommand cmd = new MySqlCommand(sql, cnx);
            using MySqlDataReader curseur = cmd.ExecuteReader();

            int indexBilan = curseur.GetOrdinal("bilan");
            int indexSecondMedicament = curseur.GetOrdinal("secondMedicament");

            while (curseur.Read()) {
                int id = curseur.GetInt32("id");
                int idPraticien = curseur.GetInt32("idPraticien");
                int idMotif = curseur.GetInt32("idMotif");
                DateTime dateEtHeure = curseur.GetDateTime("dateEtHeure");

                if (!praticiens.TryGetValue(idPraticien, out Praticien? praticien) || praticien == null) {
                    throw new InvalidOperationException($"Visite ID {id} : Praticien introuvable (ID : {idPraticien}).");
                }
                if (!motifs.TryGetValue(idMotif, out Motif? motif) || motif == null) {
                    throw new InvalidOperationException($"Visite ID {id} : Motif introuvable (ID : {idMotif}).");
                }

                Visite visite = new Visite(id, praticien, motif, dateEtHeure);

                if (!curseur.IsDBNull(indexBilan)) {
                    string bilan = curseur.GetString("bilan");
                    string idPremierMed = curseur.GetString("premierMedicament");

                    if (!medicaments.TryGetValue(idPremierMed, out Medicament? premier) || premier == null) {
                        throw new InvalidOperationException($"Visite ID {id} : Premier médicament introuvable (ID : {idPremierMed}).");
                    }

                    Medicament? second = null;
                    if (!curseur.IsDBNull(indexSecondMedicament)) {
                        string idSecondMed = curseur.GetString(indexSecondMedicament);
                        if (medicaments.TryGetValue(idSecondMed, out Medicament? sec)) {
                            second = sec;
                        }
                    }

                    visite.enregistrerBilan(bilan, premier, second);
                }

                mesVisites.Add(visite);
            }

            return mesVisites;
        }

        /// <summary>
        /// Charge les échantillons associés aux visites.
        /// </summary>
        /// <param name="cnx">Connexion MySQL active.</param>
        /// <param name="lesVisites">Liste des visites déjà chargées</param>
        /// <param name="medicaments">Liste des médicaments déjà chargés</param>
        private static void chargerMesEchantillons(MySqlConnection cnx, List<Visite> lesVisites, List<Medicament> lesMedicaments) {
            // À compléter 
        }

        /// <summary>
        /// Ajoute un nouveau rendez-vous en base de données.
        /// </summary>
        /// <param name="idPraticien">ID du praticien</param>
        /// <param name="idMotif">ID du motif</param>
        /// <param name="uneDate">Date et heure du rendez-vous</param>
        /// <returns>ID de la nouvelle visite, ou 0 en cas d'erreur</returns>
        static public int ajouterRendezVous(int idPraticien, int idMotif, DateTime uneDate) {
            // À compléter 
            return 0;
        }

        /// <summary>
        /// Supprime un rendez-vous de la base de données.
        /// </summary>
        /// <param name="idVisite">ID de la visite à supprimer</param>
        static public void supprimerRendezVous(int idVisite) {
            // À compléter 
        }

        /// <summary>
        /// Modifie la date et l'heure d'un rendez-vous.
        /// </summary>
        /// <param name="idVisite">ID de la visite à modifier</param>
        /// <param name="uneDateEtHeure">Nouvelle date et heure</param>
        static public void modifierRendezVous(int idVisite, DateTime uneDateEtHeure) {
            // À compléter 
        }

        /// <summary>
        /// Enregistre le bilan d'une visite et les échantillons associés.
        /// </summary>
        /// <param name="uneVisite">Visite à enregistrer</param>
        static public void enregistrerBilan(Visite uneVisite) {
            // À compléter 
        }

        /// <summary>
        /// Ajoute un nouveau praticien en base de données.
        /// </summary>
        /// <param name="nom">Nom du praticien</param>
        /// <param name="prenom">Prénom du praticien</param>
        /// <param name="rue">Adresse</param>
        /// <param name="codePostal">Code postal</param>
        /// <param name="ville">Ville</param>
        /// <param name="telephone">Téléphone</param>
        /// <param name="email">Email</param>
        /// <param name="unType">Type de praticien</param>
        /// <param name="uneSpecialite">Spécialité</param>
        /// <returns>ID du nouveau praticien</returns>
        static public int ajouterPraticien(string nom, string prenom, string rue, string codePostal, string ville, string telephone, string email, string unType, string uneSpecialite) {
            // À compléter 
            return 0;
        }

        /// <summary>
        /// Modifie les informations d'un praticien en base de données.
        /// </summary>
        /// <param name="lePraticien">Objet Praticien contenant les nouvelles informations</param>
        static public void modifierPraticien(Praticien lePraticien) {
            // À compléter 
        }

        /// <summary>
        /// Supprime un praticien de la base de données.
        /// </summary>
        /// <param name="id">ID du praticien à supprimer</param>
        static public void supprimerPraticien(int id) {
            // À compléter 
        }
    }
}