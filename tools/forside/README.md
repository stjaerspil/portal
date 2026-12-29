# Billederne til den nye forside (/forside-v3)

Hvert spil har et billede, der er en rigtig 3D-model bygget i kode og tegnet med Blenders tegner (Cycles). Ingen filer udefra og ingen AI.

| Fil | Hvad |
|---|---|
| `ler.py` | byggeklodserne: kugler, kasser, rør og blødt "ler", lys, kamera |
| `figurer.py` | figurer, der går igen: bamsen, koen, grisen, frøen og bilen |
| `motiver.py` | ét billede pr. spil, en funktion for hvert |
| `tegn.py` | tegner billederne og kalder `pakke.py` |
| `pakke.py` | skærer til og gemmer som webp i 640 og 320 punkter i `wwwroot/img/forside/` |

```bash
python3.13 -m venv /tmp/bv && /tmp/bv/bin/pip install bpy pillow
/tmp/bv/bin/python tools/forside/tegn.py --kladde /tmp/prøve pizza   # hurtig prøve som png, få sekunder
/tmp/bv/bin/python tools/forside/tegn.py pizza                       # færdigt billede, et par minutter
```

`bpy` er GPL og kun et værktøj på udviklerens maskine. Det følger ikke med portalen.

## Nyt spil på forsiden

1. Lav en funktion i `motiver.py`, sæt navnet i `ALLE`, og tegn billedet. Hold motivet i ro: få, store ting, der kan kendes i 90 punkter.
2. Sæt spillet ind i `FrontPage/GameShelf.cs` med slags og billede. Hører det sammen med et andet spil, så gør det til en del af samme kort.

Indtil da vises et udgivet spil med sit skærmbillede sidst under "Leg".
