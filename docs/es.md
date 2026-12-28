# Primeros pasos con QuickDrop 2.0.0

[English](../README.md) · [Descargar QuickDrop.exe](https://github.com/request10hour/rustdesk-quickdrop/releases/latest/download/QuickDrop.exe)

QuickDrop es un complemento no oficial de RustDesk. Pega la ruta completa, incluido el nombre del archivo, y transfiérelo desde QuickDrop. Puedes dejar cerrada la ventana de transferencia de RustDesk. QuickDrop funciona sin macros de teclado o ratón.

> Requiere Windows x64, .NET Framework 4.8 y la versión instalada de **RustDesk 1.5.5+73 para Windows x64**. Solo admite la compilación con el [SHA-256 verificado](../README.md#compatibility-and-privacy).

## Elige la sesión

Conéctate al equipo remoto en RustDesk y elígelo en el menú de sesiones de QuickDrop. QuickDrop lee los títulos de las ventanas y pestañas de RustDesk para identificar el ID numérico. Admite `ID@equipo`, pero no alias. En el mismo menú puedes cambiar el **Idioma**. Arrastra el margen blanco para mover la ventana.

QuickDrop abre una conexión independiente que requiere permiso para transferir archivos. El núcleo de RustDesk puede usar un inicio de sesión guardado o pedir una contraseña, un código de verificación o la aprobación del equipo remoto. QuickDrop no lee las credenciales guardadas ni almacena contraseñas o códigos.

## Recibe un archivo

Pega la ruta remota, por ejemplo `/home/demo/exports/cover.png`, y haz clic en **Recibir**. Elige una carpeta local la primera vez. QuickDrop la recordará al volver a abrirlo. El botón muestra el nombre de la carpeta. Coloca el puntero encima para ver la ruta completa o haz clic para cambiarla.

## Envía archivos

Arrastra archivos o carpetas desde el Explorador o pega una ruta local completa. La primera vez que pulses **Enviar**, aparecerá un campo para la carpeta remota. Introduce la ruta completa de una carpeta existente, como `/home/demo/inbox`, y vuelve a pulsar **Enviar**. QuickDrop recuerda el destino de cada equipo hasta que cierras la aplicación. Haz clic derecho en **Enviar** para cambiarlo.

## Lotes y cancelación

- Pega una ruta por línea. Las carpetas incluyen todas las subcarpetas, los elementos ocultos y las carpetas vacías.
- QuickDrop no sobrescribe archivos ni combina carpetas. Si un nombre ya existe, cambia el destino. No admite enlaces ni nombres que Windows rechace.
- Sigue el progreso en QuickDrop. **Esc** cancela la transferencia actual y las pendientes. Los elementos ya transferidos se conservan y en el equipo remoto pueden quedar datos incompletos.

## Compatibilidad

QuickDrop usa `librustdesk.dll` de tu instalación de RustDesk. RustDesk se distribuye por separado. La [interfaz interna de Flutter](https://github.com/rustdesk/rustdesk/blob/1.5.5/src/flutter_ffi.rs) puede cambiar entre compilaciones, por lo que QuickDrop solo carga la DLL si coincide su SHA-256.
