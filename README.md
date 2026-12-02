# Backrooms — Campaña liminal
Unity: usar la versión de ProjectSettings/ProjectVersion.txt. Abrir Assets/Scenes/MenuPrincipal.unity y pulsar Play.

Campaña procedural: 0 Lobby (explorar), 37 Poolrooms (agua superficial y movimiento lento), 6 Luces Fuera (sin linterna; Q emite un pulso y muestra la dirección de la ruta), Fun (decoración festiva y un Partygoer con IA de patrulla y persecución), ! (corredor de 540 m, obstáculos y horda que avanza). El corredor se acorta respecto al lore para una partida práctica. La horda usa movimiento colectivo, no navegación individual. No hay natación, hipotermia ni modelos artísticos externos. Todos los niveles se generan en la misma escena. No se requieren cintas ni fusibles.

Geometría por nivel: el Lobby mantiene la rejilla base; Poolrooms añade piscinas delimitadas, pasarelas secas, columnas y vigas; Luces Fuera usa marcos de paso, placas de techo y rejillas; Fun añade tarimas, arcos y guirnaldas; el corredor final añade costillas, tuberías y franjas de alerta. Estos bloques son solo visuales o están fuera de la ruta: no añaden enemigos ni dificultad.

Menú: presentación 3D procedural con pasillo, niebla, luces, post-procesado, botones tipo tarjeta, polvo flotante y fundido de entrada. Al comenzar cada nivel aparece su nombre.

WASD, ratón, Shift, F (salvo nivel 6), E para salir, Q en nivel 6, Enter siguiente nivel, R reintentar, M menú al terminar. En el nivel final la salida se activa por proximidad.

Validación: compilación C# verificada con dotnet sin errores. Falta la prueba visual final dentro de Unity.
