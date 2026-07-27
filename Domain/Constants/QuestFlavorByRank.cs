using BackBase.Domain.Enums;
using BackBase.Domain.ValueObjects;

namespace BackBase.Domain.Constants;

public static class QuestFlavorByRank
{
    public static readonly IReadOnlyDictionary<QuestRank, IReadOnlyList<QuestFlavor>> FlavorsByRank =
        new Dictionary<QuestRank, IReadOnlyList<QuestFlavor>>
        {
            [QuestRank.F] = new QuestFlavor[]
            {
                new("Rats dans la cave", "La cave de l'auberge grouille de rats affamés. Le tavernier promet une chope à qui les chassera."),
                new("Invasion de cafards", "Les cafards ont envahi le grenier du meunier. Écrase la vermine avant qu'elle ne gâte la farine."),
                new("Corbeaux voleurs", "Une nuée de corbeaux pille les semailles du village. Disperse les voleurs à plumes des champs."),
                new("La meute errante", "Des chiens errants rôdent autour des étables la nuit. Chasse la meute avant qu'elle ne morde un enfant."),
                new("Le poulailler hanté", "Quelque chose terrorise les poules chaque nuit. La fermière implore qu'on débusque le rôdeur."),
            },
            [QuestRank.E] = new QuestFlavor[]
            {
                new("Gobelins maraudeurs", "Une bande de gobelins détrousse les voyageurs sur la route. Mets fin à leurs embuscades."),
                new("Le terrier des kobolds", "Des kobolds ont creusé leur terrier sous la grange. Déloge ces petites créatures fouisseuses."),
                new("Marais de slimes", "Des slimes gluants pullulent dans la mare du moulin. Nettoie l'eau avant qu'elle ne soit perdue."),
                new("Loups affamés", "Un hiver rude pousse les loups vers le village. Repousse la meute avant la prochaine attaque."),
                new("Sentier dangereux", "Le sentier de la forêt n'est plus sûr pour les marchands. Écarte les monstres qui s'y cachent."),
            },
            [QuestRank.D] = new QuestFlavor[]
            {
                new("Les bandits de grand chemin", "Des bandits rançonnent les caravanes au col. Brise leur emprise sur la route marchande."),
                new("Braconniers du domaine", "Des braconniers pillent les bois du seigneur. Traque-les avant qu'ils ne vident la forêt."),
                new("Le déserteur armé", "Un déserteur armé terrorise les hameaux isolés. Capture ou abats ce fugitif dangereux."),
                new("Convoi de contrebande", "Des contrebandiers acheminent des marchandises volées. Intercepte le convoi avant la frontière."),
                new("Le repaire des hors-la-loi", "Une bande de hors-la-loi s'est terrée dans une grotte. Démantèle leur repaire une bonne fois."),
            },
            [QuestRank.C] = new QuestFlavor[]
            {
                new("L'ogre du pont", "Un ogre brutal exige un tribut à chaque passant. Affronte la brute qui garde le vieux pont."),
                new("Les harpies du col", "Des harpies fondent sur les voyageurs depuis les falaises. Abats ces prédatrices ailées."),
                new("La horde de gnolls", "Une horde de gnolls ravage les fermes de la vallée. Repousse ces charognards sauvages."),
                new("Le sanglier géant", "Un sanglier géant piétine les récoltes et encorne les bêtes. Mets à terre la bête enragée."),
                new("La brute des collines", "Une créature monstrueuse écume les collines la nuit. Traque la brute jusqu'à sa tanière."),
            },
            [QuestRank.B] = new QuestFlavor[]
            {
                new("Le troll des cavernes", "Un troll régénère ses blessures au fond du donjon. Trouve le moyen d'abattre ce monstre tenace."),
                new("Le golem éveillé", "Un golem de pierre garde les profondeurs oubliées. Réduis en gravats la sentinelle ancestrale."),
                new("Les gargouilles maudites", "Des gargouilles s'animent dès que la lune se lève. Brise ces gardiens de pierre ailés."),
                new("Le nécromancien", "Un nécromancien relève les morts dans les catacombes. Interromps son rituel impie à tout prix."),
                new("Les ténèbres du donjon", "Une présence maléfique hante les couloirs du donjon. Plonge dans l'ombre et purge le mal."),
            },
            [QuestRank.A] = new QuestFlavor[]
            {
                new("La wyverne des cimes", "Une wyverne fond des nuages sur les troupeaux. Abats la bête ailée avant qu'elle ne frappe la ville."),
                new("Le regard du basilic", "Un basilic pétrifie quiconque croise son regard. Affronte le serpent maudit dans son antre."),
                new("La chimère", "Une chimère à trois têtes terrorise toute la région. Seul un héros peut espérer la terrasser."),
                new("Le seigneur mort-vivant", "Un seigneur mort-vivant lève une armée de spectres. Brise sa volonté avant qu'il ne marche sur le royaume."),
                new("La bête des légendes", "Une créature des vieux contes est revenue. Prouve ta valeur en affrontant la légende vivante."),
            },
            [QuestRank.S] = new QuestFlavor[]
            {
                new("Le dragon ancestral", "Un dragon ancestral s'éveille et embrase l'horizon. Affronte le fléau des cieux dans son repaire de feu."),
                new("Fenrir déchaîné", "Le loup Fenrir a brisé ses chaînes millénaires. Seul un champion peut espérer arrêter sa rage."),
                new("Le Roi Démon", "Le Roi Démon ouvre les portes des enfers. Le sort du monde repose sur ta lame face à lui."),
                new("La liche ancienne", "Une liche ancienne défie la mort depuis des siècles. Détruis son phylactère et éteins son règne."),
                new("Le réveil du titan", "Un titan endormi sous la montagne s'éveille enfin. Affronte le colosse avant qu'il ne brise le monde."),
            },
        };
}
