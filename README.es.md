<div align="center">

<img src="docs/icone.png" width="88" alt="">

# Webcam PiP

**Tu cámara web flotando en la pantalla, como tú quieras. Hecho para quienes graban clases, tutoriales y videos.**

[Português](README.md) · [English](README.en.md) · **Español**

[![Descargar](https://img.shields.io/badge/Descargar-WebcamPip.exe-1478E6?style=for-the-badge)](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe)

![Windows 11](https://img.shields.io/badge/Windows-11-1478E6) ![C# WPF](https://img.shields.io/badge/C%23-WPF-7A5CFF) ![Dependencias: 0](https://img.shields.io/badge/dependencias-0-2BB673)

<img src="docs/demo.gif" width="820" alt="La cámara web deslizándose entre las esquinas, cambiando de estilo y acoplándose al lateral">

</div>

Webcam PiP muestra tu cámara en una ventanita sin marco, siempre por encima de las demás. Arrástrala adonde quieras, cambia su estilo con atajos y graba la pantalla con OBS o con cualquier otro grabador. No hay ventana de configuración: todo está en un menú junto al reloj.

## Qué hace

- **Tres formas:** circular, redondeada y cuadrada, en cualquier tamaño.
- **Bordes y neón:** liso o neón, en tres grosores, con nueve colores simples y seis mezclas animadas, como Cyberpunk, Aurora y Arcoíris.
- **Sombras:** suave, fuerte, de color o ninguna.
- **Color de la imagen:** balance de blancos de la cámara y ocho opciones de filtro.
- **Movimiento suave:** con los atajos, la cámara se desliza hasta su nuevo lugar.
- **Acoplar a la pantalla:** la cámara ocupa una franja vertical 9:16 y la otra ventana se ajusta sola al resto.
- **No estorba:** el programa que estás usando conserva el foco, incluso al arrastrar la cámara.
- **Tres idiomas:** portugués, inglés y español.

<img src="docs/estilos.png" alt="Ejemplos de formas, bordes, neón y sombras">

## Cómo empezar

1. Descarga [`WebcamPip.exe`](https://github.com/dimitriteixeira/webcam-pip/releases/latest/download/WebcamPip.exe). No hay que instalar nada.
2. Abre el archivo. La cámara aparece en la esquina de la pantalla.
3. Haz clic en el icono junto al reloj, o clic derecho sobre la cámara, para abrir el menú.

El menú empieza en portugués. Para cambiarlo, elige **Idioma › Español**. Si no ves el icono, búscalo en la flecha `^` de la bandeja. Para tener el programa siempre a mano, haz clic derecho en el archivo y elige **Anclar a la barra de tareas**. Después de abrir el programa una vez, el clic derecho en el icono anclado también muestra las acciones principales y la opción **Abrir menú completo**.

Hecho y probado en Windows 11. También debería funcionar en Windows 10 versión 1903 o posterior, pero aún no se ha probado.

> [!NOTE]
> El ejecutable no tiene firma digital, así que Windows puede mostrar un aviso de SmartScreen la primera vez. Si lo prefieres, [compílalo tú mismo](#compilar) en unos segundos.

## Atajos

Mantén <kbd>Ctrl</kbd> + <kbd>Alt</kbd> y usa el **teclado numérico**, con Bloq Num activado:

| Tecla | Qué hace |
|:---:|---|
| <kbd>1</kbd> | Cambia la forma |
| <kbd>2</kbd> | Cambia el borde |
| <kbd>3</kbd> | Cambia el color |
| <kbd>4</kbd> | Acopla a la izquierda |
| <kbd>6</kbd> | Acopla a la derecha |
| <kbd>0</kbd> | Vuelve al modo flotante |
| <kbd>7</kbd> | Esquinas izquierdas: abajo y luego arriba |
| <kbd>9</kbd> | Esquinas derechas: abajo y luego arriba |
| <kbd>5</kbd> | Centro |
| <kbd>8</kbd> | Cambia el filtro |
| <kbd>+</kbd> <kbd>-</kbd> | Agranda o achica (acoplada, cambia el ancho de la franja) |

<kbd>Ctrl</kbd> + <kbd>Alt</kbd> + <kbd>H</kbd> muestra u oculta la cámara. Con el ratón, arrastra para moverla y usa la rueda para cambiar el tamaño.

## Color de la imagen

<img src="docs/filtros.png" alt="La misma imagen con los ocho filtros">

- **Balance de blancos:** en automático, la cámara compensa el color de la luz y puede apagar el ambiente de tu escenario. Con una luz azul de fondo, por ejemplo, elige **Frío** o **Muy frío** para conservar el azul. El ajuste se hace en la propia cámara, así que también vale en otros programas. Para volver, elige **Automático**.
- **Filtros:** Natural, Frío, Cálido, Vívido, Suave, Cine, Retro y Blanco y negro. Funcionan con cualquier cámara y cambian solo la imagen, no el borde ni el neón.

El balance de blancos depende de la cámara: si la tuya no tiene este control, el menú lo avisa, y los filtros siguen disponibles.

## Acoplar a la pantalla

<img src="docs/encaixe.png" alt="Cámara web en una franja vertical, con otra ventana ocupando el resto de la pantalla">

Ideal para presentar un programa: tú quedas al lado y el contenido ocupa el resto de la pantalla, sin nada oculto detrás de la cámara.

La franja puede ocupar un cuarto de la pantalla, la proporción 9:16 o la mitad. El programa reserva ese espacio igual que la barra de tareas, así que cualquier ventana maximizada lo respeta. Al soltarla, las ventanas vuelven a su tamaño y lugar anteriores.

## Grabar con OBS

- Usa la fuente **Captura de pantalla**. La captura de ventana graba solo la ventana elegida, sin la cámara.
- No añadas la misma cámara como fuente en OBS: muchas cámaras solo funcionan en un programa a la vez.

## Privacidad

La imagen de la cámara solo se muestra en la pantalla. El programa no graba, no envía nada y no accede a internet. Ocultar la cámara la apaga. Las preferencias y un registro corto de la última ejecución quedan en `%APPDATA%\WebcamPip`.

## Compilar

No necesitas Visual Studio ni un SDK: el script usa el compilador de C# que ya viene con Windows.

```powershell
git clone https://github.com/dimitriteixeira/webcam-pip.git
cd webcam-pip
powershell -ExecutionPolicy Bypass -File build.ps1
```

El código está en `src/`, con comentarios en portugués:

| Archivo | Responsabilidad |
|---|---|
| `App.cs` | Inicio, atajos y coordinación |
| `PipWindow.cs` | Ventana flotante, estilos y animación |
| `Camera.cs` | Captura de la cámara |
| `Dock.cs` | Franja reservada y ajuste de las otras ventanas |
| `TrayMenu.cs`, `Menu.xaml` | Menú de la bandeja |
| `TaskbarMenu.cs` | Acciones en el icono de la barra de tareas |
| `Lang.cs` | Traducciones |
| `Style.cs`, `Filter.cs`, `Settings.cs` | Colores, filtros y preferencias |

Para probarlo sin encender la cámara, usa `WebcamPip.exe --teste` o `WebcamPip.exe --teste foto.png`. ¿Quieres ayudar con otro idioma? Basta una columna nueva en `Lang.cs`.

## Licencia

[MIT](LICENSE): úsalo, modifícalo y compártelo libremente, conservando el aviso de autoría.

---

<sub>La persona de las imágenes es ficticia, generada por IA.</sub>
