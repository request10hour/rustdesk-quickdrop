# Primeros pasos con QuickDrop 2.1.0

[English](../README.md) · [**Descargas**](https://request10hour.github.io/rustdesk-quickdrop/es/#downloads) · [Compatibilidad y pruebas](compatibility.md)

QuickDrop es un complemento no oficial de RustDesk. Pega la ruta completa, incluido el nombre del archivo, y transfiérelo desde QuickDrop. Puedes dejar cerrada la ventana de transferencia de RustDesk. QuickDrop funciona sin macros de teclado o ratón.

> Se requiere una versión de escritorio oficial compatible de RustDesk 1.5.5. QuickDrop verifica el núcleo instalado antes de conectarse. [Notas de la versión](https://github.com/request10hour/rustdesk-quickdrop/releases/tag/v2.1.0)

## Antes de empezar

- **Windows** · Abre el EXE portátil o instala el MSI para tu cuenta. Elige la misma arquitectura que RustDesk. Se requiere .NET Framework 4.8 en x64 o 4.8.1 en ARM64.
- **Linux** · Instala el paquete de tu distribución y ejecuta quickdrop. Si eliges el archivo comprimido, extráelo y ejecuta ./QuickDrop/quickdrop. Requiere Python 3.9 o posterior y Tk 8.6 o posterior. Comprueba la compatibilidad con quickdrop --doctor.
- **macOS** · El mismo ZIP sirve para Intel y Apple Silicon. Instala RustDesk en Aplicaciones y Python con Tk desde python.org para tu arquitectura. Esta versión sin firma ni certificación no se ha probado en Mac. macOS podría bloquearla.

Los archivos no están firmados. Comprueba el SHA-256 antes de abrirlos. [SHA-256](https://github.com/request10hour/rustdesk-quickdrop/releases/download/v2.1.0/SHA256SUMS.txt)

## Elige la sesión

Elige la sesión en QuickDrop. Si Linux o macOS ocultan el título de la ventana, introduce el ID numérico de RustDesk.

Conéctate al equipo remoto en RustDesk y elígelo en el menú de sesiones de QuickDrop. QuickDrop lee los títulos de las ventanas y pestañas de RustDesk para identificar el ID numérico. Admite `ID@equipo`, pero no alias. En el mismo menú puedes cambiar el **Idioma**. Arrastra el margen blanco para mover la ventana.

QuickDrop abre una conexión independiente que requiere permiso para transferir archivos. El núcleo de RustDesk puede usar un inicio de sesión guardado o pedir una contraseña, un código de verificación o la aprobación del equipo remoto. QuickDrop no lee las credenciales guardadas ni almacena contraseñas o códigos.

## Recibe un archivo

Pega la ruta remota, por ejemplo `/home/demo/exports/cover.png`, y haz clic en **Recibir**. Elige una carpeta local la primera vez. QuickDrop la recordará al volver a abrirlo. El botón muestra el nombre de la carpeta. Coloca el puntero encima para ver la ruta completa o haz clic para cambiarla.

## Envía archivos

En Windows puedes arrastrar elementos del Explorador. En Linux y macOS, haz clic derecho en el campo de ruta para elegir archivos o una carpeta. La primera vez que pulses **Enviar**, aparecerá un campo para la carpeta remota. Introduce la ruta completa de una carpeta existente, como `/home/demo/inbox`, y vuelve a pulsar **Enviar**. QuickDrop recuerda el destino de cada equipo hasta que cierras la aplicación. Haz clic derecho en **Enviar** para cambiarlo.

## Lotes y cancelación

- Pega una ruta por línea. Las carpetas incluyen todas las subcarpetas, los elementos ocultos y las carpetas vacías.
- QuickDrop no sobrescribe archivos ni combina carpetas. Si un nombre ya existe, cambia el destino. No admite enlaces ni nombres que Windows rechace.
- Sigue el progreso en QuickDrop. **Esc** cancela la transferencia actual y las pendientes. Los elementos ya transferidos se conservan y en el equipo remoto pueden quedar datos incompletos.

## Compatibilidad

Proyecto independiente sin afiliación con RustDesk. Se requiere una versión de escritorio oficial compatible de RustDesk 1.5.5. QuickDrop verifica el núcleo instalado antes de conectarse. [RustDesk 1.5.5](https://github.com/rustdesk/rustdesk/releases/tag/1.5.5) · [SHA-256](compatibility.md)
