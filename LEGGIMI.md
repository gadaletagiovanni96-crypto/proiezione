# Proiezione

Programma per Windows (10/11, 64 bit) per proiettare un logo fisso e far partire un video quando vuoi.
Non serve installare nulla: niente server, niente VLC, niente .NET.

## Avvio
1. Estrai lo zip in una cartella (es. `C:\Proiezione`).
2. Collega il proiettore e imposta Windows su **Estendi** (tasto `Win + P` → *Estendi*).
3. Apri `Proiezione.exe`.

Se Windows mostra "Windows ha protetto il PC": *Ulteriori informazioni* → *Esegui comunque*
(compare perché l'exe non ha una firma digitale).

## Uso
1. **Logo**: Sfoglia… e scegli l'immagine (PNG, JPG…).
2. **Video**: Sfoglia… e scegli il file (MP4, MOV, MKV, AVI, WMV, anche 4K/HEVC e di diversi GB).
3. **Schermo proiettore**: di default è già selezionato il secondo schermo.
4. **Uscita audio**: scegli le cuffie (o la scheda audio verso il mixer).
5. Premi **PROIETTA**: sul proiettore compare il logo a tutto schermo.
   Il video intanto viene aperto e tenuto fermo sul primo fotogramma, nascosto dietro il logo.
6. **PLAY**: il video parte all'istante. **PAUSA** lo ferma sul fotogramma corrente.
   **STOP / LOGO** torna al logo e riavvolge il video, già pronto per il prossimo PLAY.

Il video viene letto direttamente dal disco mentre scorre, senza caricarlo prima in memoria: non c'è
attesa anche con file molto grandi. La decodifica usa la scheda video (GPU) quando possibile.

### Opzioni
- *A fine video torna al logo* (attiva di default).
- *In pausa mostra il logo* invece del fotogramma fermo.
- **MOSTRA LOGO / MOSTRA VIDEO**: passa al volo dal logo al video e viceversa.
- Barra di avanzamento per spostarsi nel video, volume, tempo trascorso e rimanente.

### Tasti rapidi (con la finestra regia in primo piano)
| Tasto  | Azione                    |
|--------|---------------------------|
| SPAZIO | Play / Pausa              |
| ESC    | Stop e torna al logo      |
| L      | Mostra logo / video       |
| F5     | Proietta / chiudi         |

Le scelte (logo, video, schermo, audio, volume) vengono ricordate alla prossima apertura.

## Consigli per l'uso professionale
- Tieni i video su un disco interno o un SSD USB 3, non su una chiavetta lenta o sulla rete.
- Fai una prova completa prima dell'evento, con il proiettore e le cuffie collegati.
- Se colleghi le cuffie dopo aver aperto il programma, premi **Aggiorna** accanto a "Uscita audio".

## Compilare dai sorgenti
```
dotnet publish src/Proiezione/Proiezione.csproj -c Release -o out/Proiezione
```
Ogni push su GitHub compila il programma su Windows, lo verifica con un autotest
(proietta → play → pausa → stop) e pubblica lo zip tra gli artifact della build.
