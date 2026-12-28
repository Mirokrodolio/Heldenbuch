namespace Ancaria.Kern.Netz
{
    public static class Texte
    {
        public static string Urteil(Sitzung.CodeUrteil u, bool alsGastgeber)
        {
            switch (u)
            {
                case Sitzung.CodeUrteil.Leer:
                    return T.X("Füge hier den Code ein.", "Paste the code here.");
                case Sitzung.CodeUrteil.Unvollstaendig:
                    return T.X(
                        "Der Code ist nicht vollständig. Kopier ihn noch einmal ganz.",
                        "The code is not complete. Copy all of it again."
                    );
                case Sitzung.CodeUrteil.AndereFassung:
                    return T.X(
                        "Der Code stammt aus einer anderen Fassung dieses Programms. Bringt beide es auf den neuesten Stand.",
                        "The code comes from another version of this program. Both of you should update it."
                    );
                case Sitzung.CodeUrteil.PaketCode:
                    return T.X(
                        "Das ist ein Paket-Code für Mods. Gib ihn auf der Startseite ein: „Mod-Auswahl verwalten“, dann „Mit einem Freund“.",
                        "This is a package code for mods. Enter it on the start page: “Manage selection”, then “With a friend”."
                    );
                case Sitzung.CodeUrteil.Antwort:
                    return alsGastgeber
                        ? ""
                        : T.X(
                            "Das ist eine Antwort, keine Einladung. Der Gastgeber muss sie bei sich eingeben.",
                            "This is an answer, not an invitation. The host has to enter it."
                        );
                case Sitzung.CodeUrteil.Einladung:
                    return alsGastgeber
                        ? T.X(
                            "Das ist eine Einladung, keine Antwort. Willst du selbst beitreten? Dann nimm „Ich habe einen Code“.",
                            "This is an invitation, not an answer. Do you want to join? Then choose “I have a code”."
                        )
                        : "";
                default:
                    return T.X(
                        "Dieser Code stimmt nicht. Prüf jedes Zeichen oder kopier ihn noch einmal.",
                        "This code is wrong. Check every character or copy it again."
                    );
            }
        }

        public static string AntwortPasstNicht =>
            T.X(
                "Diese Antwort gehört zu keiner deiner offenen Einladungen. Dein Freund muss deinen jetzigen Code nehmen.",
                "This answer does not belong to any of your open invitations. Your friend has to use your current code."
            );

        public static string Kurz(PlatzBild p, bool gast)
        {
            switch (p.Lage)
            {
                case Lage.Vorbereiten:
                    return T.X("Wird vorbereitet", "Preparing");
                case Lage.CodeBereit:
                    return p.Grund == Grund.FreundBeendet ? T.X("Verbindung beendet", "Connection ended")
                        : p.Grund == Grund.FreundWeg ? T.X("Verbindung weg", "Connection lost")
                        : T.X("Wartet auf deinen Freund", "Waiting for your friend");
                case Lage.Suche:
                    return gast
                        ? T.X("Sucht den Gastgeber", "Looking for the host")
                        : T.X("Sucht deinen Freund", "Looking for your friend");
                case Lage.AntwortZeigen:
                    return T.X("Der Gastgeber braucht deine Antwort", "The host needs your answer");
                case Lage.Verbunden:
                    return T.X("Verbunden", "Connected");
                case Lage.Unterbrochen:
                    return T.X("Unterbrochen", "Interrupted");
                default:
                    return T.X("Keine Verbindung", "No connection");
            }
        }

        public static string Lang(PlatzBild p, bool gast)
        {
            switch (p.Lage)
            {
                case Lage.Vorbereiten:
                    return T.X(
                        "Ich frage nach, wie dein PC von außen zu erreichen ist. Das dauert ein paar Sekunden.",
                        "I am finding out how your PC can be reached from outside. This takes a few seconds."
                    );
                case Lage.CodeBereit:
                    switch (p.Grund)
                    {
                        case Grund.FreundBeendet:
                            return T.X(
                                "Dein Freund hat die Verbindung beendet. Mit demselben Code kann er wiederkommen.",
                                "Your friend ended the connection. They can come back with the same code."
                            );
                        case Grund.FreundWeg:
                            return T.X(
                                "Dein Freund ist nicht mehr verbunden. Der Code gilt weiter, er kommt von selbst zurück.",
                                "Your friend is no longer connected. The code still works, they will come back by themselves."
                            );
                        case Grund.CodeNeu:
                            return T.X(
                                "Deine Internetadresse hat sich geändert. Schick deinem Freund diesen neuen Code.",
                                "Your internet address has changed. Send your friend this new code."
                            );
                        case Grund.NurHeimnetz:
                            return T.X(
                                "Kein Internet gefunden. Dieser Code gilt nur für PCs in deinem Heimnetz.",
                                "No internet found. This code only works for PCs in your home network."
                            );
                        case Grund.StrengerRouter:
                            return T.X(
                                "Schick den Code deinem Freund. Dein Router ist streng: Klappt es nicht, soll dein Freund dich einladen.",
                                "Send the code to your friend. Your router is strict: if it does not work, let your friend invite you."
                            );
                        default:
                            return T.X(
                                "Schick diesen Code deinem Freund, zum Beispiel per WhatsApp oder Discord.",
                                "Send this code to your friend, for example by WhatsApp or Discord."
                            );
                    }
                case Lage.Suche:
                    return gast
                        ? T.X("Ich suche den Weg zum Gastgeber.", "I am looking for the way to the host.")
                        : T.X(
                            "Ich suche den Weg zu deinem Freund. Sein Programm muss offen bleiben.",
                            "I am looking for the way to your friend. Their program has to stay open."
                        );
                case Lage.AntwortZeigen:
                    return p.Grund == Grund.StrengerRouter
                        ? T.X(
                            "Der Router des Gastgebers lässt dich noch nicht herein. Schick ihm diese Antwort, er gibt sie bei sich ein. Dein Router ist streng: Klappt es nicht, lade du ihn ein.",
                            "The host's router does not let you in yet. Send them this answer, they enter it on their side. Your router is strict: if it does not work, invite them instead."
                        )
                        : T.X(
                            "Der Router des Gastgebers lässt dich noch nicht herein. Schick ihm diese Antwort. Sobald er sie bei sich eingibt, seid ihr verbunden.",
                            "The host's router does not let you in yet. Send them this answer. As soon as they enter it on their side, you are connected."
                        );
                case Lage.Verbunden:
                    return gast
                        ? T.X("Du bist mit dem Gastgeber verbunden.", "You are connected to the host.")
                        : T.X("Dein Freund ist da.", "Your friend is here.");
                case Lage.Unterbrochen:
                    return T.X(
                        "Gerade kommt nichts an. Ich versuche, die Verbindung zurückzuholen. Lasst das Spiel offen.",
                        "Nothing arrives at the moment. I am trying to get the connection back. Keep the game open."
                    );
                default:
                    switch (p.Grund)
                    {
                        case Grund.KeinWeg:
                            return T.X(
                                "Kein Weg zu deinem Freund. Lass dich von ihm einladen. Klappt das auch nicht, erlaubt in einem der Router UPnP oder nehmt ein Handy als Hotspot.",
                                "No way to your friend. Let them invite you. If that fails too, allow UPnP in one of the routers or use a phone as hotspot."
                            );
                        case Grund.KeinInternet:
                            return T.X(
                                "Kein Internet gefunden, und im Heimnetz antwortet niemand. Ist dein PC online, und hat der Gastgeber sein Programm offen?",
                                "No internet found, and nobody answers in the home network. Is your PC online, and does the host have the program open?"
                            );
                        case Grund.CodeVergeben:
                            return T.X(
                                "Diesen Code benutzt schon jemand. Lass dir vom Gastgeber einen eigenen geben.",
                                "Somebody already uses this code. Ask the host for one of your own."
                            );
                        case Grund.AndereFassung:
                            return T.X(
                                "Ihr habt verschiedene Fassungen dieses Programms. Bringt beide es auf den neuesten Stand.",
                                "You have different versions of this program. Both of you should update it."
                            );
                        case Grund.Beendet:
                            return T.X("Der Gastgeber hat die Einladung beendet.", "The host has ended the invitation.");
                        case Grund.FreundWeg:
                            return T.X(
                                "Der Gastgeber antwortet nicht mehr. Ich versuche es weiter.",
                                "The host no longer answers. I keep trying."
                            );
                        default:
                            return T.X("Das Netzwerk dieses PCs geht gerade nicht.", "The network of this PC does not work right now.");
                    }
            }
        }

        public static string Kaputt =>
            T.X(
                "Das Netzwerk dieses PCs geht gerade nicht. Beende die Einladung und versuch es noch einmal.",
                "The network of this PC does not work right now. End the invitation and try again."
            );

        public static string AmpelKurz(Ampel a) =>
            a == Ampel.Gruen ? T.X("Passt zusammen", "Fits together")
            : a == Ampel.Gelb ? T.X("Kann klappen, aber nicht alles ist gleich", "May work, but not everything is the same")
            : T.X("So noch nicht: Gleicht das erst an", "Not yet: fix this first");
    }
}
