# Sfida in baita

Quiz a squadre per il compleanno, da giocare in baita su un tablet Android.
App Blazor WebAssembly installabile (PWA): dopo il primo caricamento funziona anche senza internet.

## Come è fatto

- `src/BirthdayGame.Core`: regole del gioco, punteggi e salvataggio. C# puro, senza dipendenze.
- `src/BirthdayGame`: l'app (pagine, grafica, contenuti in `wwwroot/data`, immagini in `wwwroot/images`).
- `tests/BirthdayGame.Tests`: test delle regole, partite simulate e controllo dei file dei contenuti.

## Come si vince

La serata è un percorso dalla baita alla vetta. Dentro ogni gioco si fanno punti, che servono solo a stabilire il piazzamento in quel gioco; a fine gioco, nella schermata del percorso, le pedine avanzano: 5 caselle al primo, 3 al secondo, 1 al terzo (a pari punti stesse caselle, chi fa zero resta fermo). Così nessun gioco pesa più degli altri.

Sul percorso ci sono le caselle con la torta: chi ci finisce sopra riceve una domanda sui festeggiati, che dicono se la risposta è giusta (giusta = avanti di 2, sbagliata = indietro di 2). Prima compare solo l'avviso, poi il conduttore apre la schermata con la domanda. Le domande si scrivono direttamente nell'app: schermata iniziale > **Domande sui festeggiati** (oppure pulsante **Domande** nel percorso). Restano salvate sul tablet e si possono esportare e ricaricare su un altro dispositivo con "Carica un backup".

Finiti i cinque giochi si può premere **Nuovo giro di giochi**: tornano tutti giocabili con domande nuove e le pedine restano dove sono. Si va avanti finché qualcuno arriva in vetta, oppure si chiude quando si vuole con «Proclama i vincitori». Vince chi arriva più in alto.

Ogni gioco concluso e premiato si può rigiocare subito (tocca il gioco nell'elenco del percorso: compare "Rigioca"), sempre con domande nuove. Dal pannello **Conduttore > Riavvia la partita** si ricomincia da capo con le stesse squadre.

Sul podio compare un QR code: inquadrandolo con un telefono si apre l'attestato di vittoria della squadra. Il telefono deve avere internet e l'app deve essere pubblicata (dal PC di sviluppo il codice punta a `localhost`, quindi funziona solo sul PC stesso).

Le domande sui festeggiati di partenza sono in `wwwroot/data/festeggiati.json`: vengono caricate al primo avvio su ogni dispositivo, poi si modificano dall'app. Attenzione: pubblicando su GitHub Pages quel file è leggibile da chiunque conosca l'indirizzo.

Punti e caselle sono salvati come elenco di eventi sul tablet a ogni azione: se l'app si chiude si riprende da dove si era, e il conduttore può correggere o annullare qualsiasi assegnazione dal pannello "Conduttore".

## Aprirlo e avviarlo in Visual Studio

1. Menu **File > Apri > Progetto o soluzione...**, scegli `BirthdayGame.sln`.
2. In **Esplora soluzioni** (pannello a destra), tasto destro sul progetto **BirthdayGame** > **Imposta come progetto di avvio**.
3. Premi **F5**: si apre il browser con l'app. La prima volta Visual Studio scarica i pacchetti NuGet.

Per lanciare i test: menu **Visualizza > Terminale**, poi:

```
dotnet run --project tests/BirthdayGame.Tests
```

Deve terminare con "Tutti i … test superati". Rilancialo ogni volta che modifichi un file in `wwwroot/data`: controlla anche che i contenuti siano validi e che le immagini esistano.

## Modificare i contenuti

Tutti in `src/BirthdayGame/wwwroot/data` (si possono scrivere commenti con `//`):

| File | Cosa contiene |
|---|---|
| `jeopardy.json` | 5 temi, 5 domande per ogni valore (da 100 a 500); la risposta sbagliata toglie il valore della casella (`penaltyOnWrong`) |
| `intesa.json` | parole, secondi per squadra, punti a parola, numero massimo di "passo", penalità del pulsante "Errore" |
| `ghigliottina.json` | coppie di parole (`correct` = 0 o 1, la parola giusta) e soluzione |
| `top100.json` | le classifiche (una voce per posizione, dalla prima all'ultima), classifiche per round, risposte per squadra |
| `dove-accade.json` | fatti curiosi con quattro opzioni, la posizione di quella giusta e una riga di spiegazione |
| `piu-votata.json` | domande con cinque risposte dalla più detta alla meno detta (scritte a tavolino: non sono sondaggi reali) |
| `percorso.json` | lunghezza del percorso, caselle per piazzamento, caselle speciali, domande bonus dei rifugi |

### Archivi più grandi del necessario

Ogni file contiene più contenuti di quanti ne servano per una partita. A ogni nuova partita il gioco estrae a caso:

- Jeopardy: per ogni tema e per ogni valore, una delle 5 domande disponibili;
- Top 100: 5 classifiche su 15;
- Intesa, Ghigliottina, Dove accade?, Più votata: ordine casuale.

Il tablet ricorda cosa è già uscito e nelle partite successive propone prima ciò che non si è mai visto (con i contenuti attuali: 5 tabelloni Jeopardy completamente diversi, 18 ghigliottine, 237 parole, 124 domande finali). Quando un archivio si esaurisce si ricomincia. Per azzerare la memoria: pannello **Conduttore > Dimentica le domande già uscite**.

Per aggiungere contenuti basta allungare gli elenchi nei JSON, con `id` sempre diversi.



## Pubblicare su GitHub Pages

1. Crea il repository su GitHub e carica il codice (in Visual Studio: menu **Git > Crea repository Git...**).
2. Su GitHub: **Settings > Pages**, alla voce **Source** scegli **GitHub Actions**.
3. A ogni push sul ramo `main` parte da solo il flusso "Pubblica su GitHub Pages" (scheda **Actions**): esegue i test, compila e pubblica.
4. L'app sarà su `https://<utente>.github.io/<nome-repository>/`.

## Sul tablet

1. Apri l'indirizzo con Chrome, con internet.
2. Menu **⋮** in alto a destra > **Aggiungi a schermata Home** (o **Installa app**).
3. Apri l'app dall'icona e aspetta qualche secondo: scarica tutto per l'offline.
4. Prova in modalità aereo prima di partire.

Dopo aver pubblicato modifiche: apri l'app con internet, chiudila e riaprila. La nuova versione si attiva alla seconda apertura.

Prima della serata, dal pannello conduttore attiva "Schermo sempre acceso". Durante il gioco usa "Esporta backup" per avere una copia della partita.

## Font

Unbounded e Atkinson Hyperlegible, licenza SIL Open Font License (testi in `wwwroot/fonts`).
