<p align="center">
  <img src="assets/icon.png" alt="HuanYi" width="84" height="84">
</p>
<h1 align="center">HuanYi · Traducción sin conexión para Windows</h1>
<p align="center">Selecciona texto para traducirlo al chino simplificado. También puedes extraer texto de la pantalla y anotar capturas sin salir de tu equipo.</p>
<p align="center"><strong>Tus datos se procesan solo en este equipo. HuanYi funciona sin conexión al seleccionar texto, capturar la pantalla, reconocer caracteres y traducir. No sube textos, imágenes ni traducciones.</strong></p>
<p align="center">
  <img src="assets/version.svg" alt="v1.9.2">
  <img src="assets/platform.svg" alt="Windows x64">
  <img src="assets/license.svg" alt="Source available · MIT + Commons Clause 1.0">
</p>
<p align="center"><a href="../README.md">简体中文</a> · <a href="README.en.md">English</a> · <a href="README.ar.md">العربية</a> · <a href="README.ja.md">日本語</a> · <a href="README.es.md">Español</a> · <a href="README.pt-BR.md">Português (Brasil)</a></p>

**[Descargar el EXE independiente](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.exe)** · [ZIP completo](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-win-x64.zip) · [Código fuente](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/HuanYi-1.9.2-source.zip) · [SHA-256](https://github.com/JackLumo/huanyi-translator/releases/download/v1.9.2/SHA256SUMS.txt) · [Novedades](../CHANGELOG.md)

Selecciona una frase en el navegador, en un chat o en un documento. Al soltar el botón del ratón, una ventana flotante muestra el idioma detectado y la traducción al chino. Para leer texto de una imagen o un documento escaneado, delimita una zona de la pantalla. El reconocimiento y la traducción se ejecutan en la CPU de tu equipo, sin cuenta ni servicios en la nube.

<p align="center">
  <img src="assets/selection.png" width="47%" alt="Traducción de frases en inglés y coreano dentro de un párrafo en chino">
  <img src="assets/ocr.png" width="47%" alt="Texto reconocido con opciones para copiar o traducir">
</p>
<p align="center">
  <img src="assets/annotation.png" width="94%" alt="Editor de capturas con una flecha, un recuadro y una nota">
</p>

Los ejemplos son ficticios. La interfaz y las traducciones están en chino simplificado. Los enlaces de arriba cambian el idioma de la guía.

## Guía rápida

Las animaciones muestran ejemplos ficticios en la interfaz en chino. Haz clic en una para ampliarla.

<table>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>Traducir una selección</strong><br>
      <a href="assets/select.gif"><img src="assets/select.gif" alt="Arrastra el ratón sobre el texto y suelta el botón para ver el idioma y la traducción." width="100%"></a><br>
      Arrastra el ratón sobre el texto y suelta el botón para ver el idioma y la traducción.
    </td>
    <td width="50%" align="center" valign="top">
      <strong>Anotar una captura · <kbd>Alt + A</kbd></strong><br>
      <a href="assets/capture.gif"><img src="assets/capture.gif" alt="Haz clic en la miniatura, dibuja una flecha y pulsa Esc para copiar y cerrar." width="100%"></a><br>
      Haz clic en la miniatura, dibuja una flecha y pulsa Esc para copiar y cerrar.
    </td>
  </tr>
  <tr>
    <td width="50%" align="center" valign="top">
      <strong>Reconocer texto en pantalla · <kbd>Alt + Q</kbd></strong><br>
      <a href="assets/ocr.gif"><img src="assets/ocr.gif" alt="Encuadra el texto de la imagen, revísalo y pulsa 复制文字 para copiarlo." width="100%"></a><br>
      Encuadra el texto de la imagen, revísalo y pulsa 复制文字 para copiarlo.
    </td>
    <td width="50%" align="center" valign="top">
      <strong>Traducir una captura · <kbd>Alt + Z</kbd></strong><br>
      <a href="assets/translate.gif"><img src="assets/translate.gif" alt="Selecciona la zona y compara el original con la traducción al chino simplificado." width="100%"></a><br>
      Selecciona la zona y compara el original con la traducción al chino simplificado.
    </td>
  </tr>
</table>

| Acción | Resultado | Portapapeles |
| --- | --- | --- |
| Arrastra para seleccionar o haz doble clic en una palabra | La traducción aparece junto al puntero o en una posición fija. Puedes desplegar el original. | Sin copia automática |
| **Alt + A** | Haz clic en la vista previa para añadir flechas, recuadros o texto, ocultar datos o guardar un PNG | En modo normal se copia el original de inmediato y se actualiza con cada cambio |
| **Alt + Q** | Reconoce el texto. Pulsa 复制文字 para copiar o 翻译为中文 para traducir. | Solo copia texto si lo pides |
| **Alt + Z** | Reconoce y traduce directamente una zona de la pantalla | Sin copia automática |

Cuando una frase en chino contiene palabras de otros idiomas, HuanYi intenta conservar el chino, los enlaces y los identificadores. Por ejemplo, traduce `Pending` como `待处理` y `1시간 전` como `1 小时前`.

### Editar una captura

La captura normal se copia al soltar el ratón. Deja el puntero unos 0,3 segundos sobre la miniatura de la esquina inferior derecha para ver la imagen a tamaño real. Desplázalo para recorrer imágenes grandes. Haz clic para abrir el editor.

En el editor, **Esc** copia la imagen actual con las marcas y el texto que estés escribiendo y cierra la ventana. También reemplaza el texto que hayas copiado con el OCR. Si quieres conservar ese texto, pulsa 完成 (Listo).

- Arrastra para dibujar una flecha o un rectángulo. Mantén pulsada Mayús para trazar un cuadrado u orientar la flecha en incrementos de 45°. Puedes mover cualquiera de los dos extremos.
- Elige 文字 y haz clic en la imagen para escribir. Los controles verdes permiten mover el texto y cambiar su tamaño. Pulsa Intro para confirmar o Mayús + Intro para insertar otra línea. Después puedes arrastrar la nota, ajustar las esquinas o hacer doble clic para corregirla.
- Usa las flechas del teclado para ajustar la posición, Supr para borrar, Ctrl + Z para deshacer y Ctrl + Y para rehacer. La imagen se ajusta a la ventana sin deformarse. Amplía con la rueda y arrastra con la barra espaciadora pulsada para desplazarte. Ctrl + 1 muestra el tamaño real, Ctrl + 0 ajusta la vista y Ctrl + S guarda un PNG con la resolución original.
- [OCR en el editor](assets/editor-ocr.png) · Pulsa 识别文字 o Ctrl + Shift + O. El OCR ignora las flechas y los textos añadidos y mantiene ocultos los datos cubiertos. Pulsa 复制文字 para copiar todo o selecciona un fragmento y pulsa 复制选中.

### Ocultar datos antes de copiar con Shift

Mantén pulsada **Shift** mientras arrastras y espera a que aparezca 隐私截图 antes de soltar el ratón. La tarjeta de la esquina oculta la imagen. Haz clic en ella y usa 马赛克 o **M** para tapar cada dato sensible con un pequeño margen alrededor. Revisa el resultado y pulsa **Esc** o 完成 para copiar. Este modo requiere al menos una zona cubierta para exportar. Pulsa × para descartar la captura.

El mosaico usa bloques opacos de colores independientes del original. Al exportar se reemplazan los píxeles cubiertos. El OCR del editor también excluye esas zonas. El original se mantiene en memoria para poder deshacer los cambios.

<details>
<summary>Ver cómo ocultar datos antes de copiar</summary>

<img src="assets/redact.gif" width="960" alt="Ver cómo ocultar datos antes de copiar">

</details>

> En modo normal, Alt + A copia primero el original. Las ediciones posteriores no pueden retirar copias que ya haya leído otra aplicación. HuanYi pide a Windows que excluya las copias del historial y de la sincronización entre dispositivos. Otras aplicaciones locales pueden leer el portapapeles. [Seguridad y privacidad](../SECURITY.md)

### Cambiar los atajos de captura

Haz clic en 译 en el área de notificación y después en 更改 (Cambiar) en la tarjeta correspondiente. Selecciona las teclas con el ratón o pulsa la combinación y haz clic en 保存 (Guardar). Incluye Ctrl o Alt, o ambas, y una letra, un número o F1–F11. También puedes añadir Shift. Si hay un conflicto, usa el ratón para no activar otra aplicación. El cambio es inmediato y se mantiene al reiniciar. Si falla, se conserva el atajo anterior. Para volver al valor predeterminado, pulsa 恢复默认 y guarda.

<details>
<summary>Cambiar los atajos de captura</summary>

<img src="assets/shortcuts.png" width="488" alt="Cambiar los atajos de captura">

</details>

## Instalación

Necesitas Windows 10 versión 1809 o posterior, o Windows 11, en un equipo x64 con .NET Framework 4.8 y un [entorno de ejecución de Visual C++ x64](https://learn.microsoft.com/es-es/cpp/windows/latest-supported-vc-redist) compatible. El modelo ocupa unos 1,47 GB. Reserva al menos 4 GB para la descarga y la extracción.

1. Elige un paquete en [Versiones](https://github.com/JackLumo/huanyi-translator/releases). **Los ejecutables no tienen firma digital.** En PowerShell, ejecuta `Get-FileHash .\HuanYi-1.9.2-win-x64.exe -Algorithm SHA256` y compara el resultado con la entrada correspondiente en SHA256SUMS.txt. Si elegiste el ZIP, cambia el nombre del archivo.
2. El EXE independiente se extrae la primera vez en `%LOCALAPPDATA%\HuanYi\1.9.2`. Si usas el ZIP, extrae todo en una carpeta nueva con permisos de escritura y abre `HuanYi.exe` sin separarlo de `离线组件`.
3. Espera a que se carguen los componentes. Haz clic en 译 en el área de notificación para probar los ejemplos. Con el botón derecho puedes pausar, reanudar, capturar o salir. Arrastra la barra de título de la ventana flotante para fijarla y pulsa la chincheta para que vuelva a seguir al puntero.
4. Haz clic con el botón derecho en 译 y activa 登录时自动启动 para iniciar el programa en la bandeja al entrar en tu cuenta de Windows. Cerrar una ventana flotante o el editor no cierra la aplicación. Si eliges 退出, tendrás que abrirla de nuevo o esperar al próximo inicio de sesión.

<p align="center"><img src="assets/trial.png" width="435" alt="Ejemplos y atajos de teclado en el área de notificación"></p>

## Actualización y desinstalación

Si has activado el inicio automático, desactívalo antes de mover, actualizar o desinstalar el programa. Puedes volver a activarlo en la nueva versión.

Cierra la aplicación desde el área de notificación. Instala cada versión en una carpeta nueva. Para conservar el glosario y las preferencias, copia solo `常用短语.txt`, `专名对照.tsv`, `快捷键.ini` y `位置与选项.ini` desde la carpeta `离线组件` anterior. Para desinstalar, guarda tus datos y elimina la carpeta de la versión, la descarga y la carpeta de extracción del EXE independiente. Los PNG guardados por separado permanecen en su ubicación.

## Preguntas frecuentes

**¿Por qué no se detecta una selección?**

En Chrome, AdsPower, Ego y otras aplicaciones depende de cómo exponga el texto cada control. Activa el reconocimiento de texto resaltado en el menú del área de notificación. Una vista protegida, un lienzo o un aviso que ya ha desaparecido pueden impedir la lectura. Si el texto aún es visible, usa Alt + Z.

**¿Cómo puedo mejorar la precisión?**

Amplía la página y encuadra una línea completa con poco fondo. Las palabras breves y el japonés escrito solo con kanji pueden ser ambiguos. Comprueba importes, fechas y negaciones en el original. El límite es de 4.000 unidades de código UTF-16 por traducción.

**¿Qué hago si otro programa usa el atajo?**

También puedes iniciar la función desde el título de la tarjeta o el menú del área de notificación. Si aparece 已占用, haz clic en 更改 y elige otra combinación.

**¿Puedo añadir terminología?**

Con el programa cerrado, edita `离线组件\常用短语.txt` en UTF-8 siguiendo el [ejemplo](phrases.example.txt). Reinicia la aplicación. Los textos habituales de interfaz tienen reglas propias y la traducción puede variar según el contexto.

**¿Cómo fijo la traducción de un nombre propio?**

Cierra la aplicación y crea el archivo `专名对照.tsv` en `离线组件` con codificación UTF-8. En cada línea escribe el nombre, su traducción al chino y, si quieres, el idioma. Separa las columnas con tabulaciones. Un ejemplo sería `North Station`, `北站` y `英语`. Reinicia la aplicación. La regla reconoce el nombre completo aunque ocupe dos líneas y omite las coincidencias parciales. La lista se guarda solo en este equipo.

## Compilar desde el código fuente

En Windows x64, abre PowerShell en la raíz del repositorio y ejecuta `.\tools\Build.ps1 -Test`. La compilación y las pruebas básicas funcionan sin conexión. Consulta la [guía de compilación y empaquetado](BUILD.md), la [estructura del código](ARCHITECTURE.md) y las [dependencias](DEPENDENCIES.md).

## Contacto y comentarios

Para errores comunes, abre una incidencia en [GitHub Issues](https://github.com/JackLumo/huanyi-translator/issues) con ejemplos ficticios. Para cuestiones de seguridad o privacidad, consulta [SECURITY.md](../SECURITY.md) y escribe en privado a [@YingYingUu](https://t.me/YingYingUu) por Telegram.

## Licencia y uso comercial

El código propio de HuanYi está **disponible para consulta y modificación** bajo [MIT con Commons Clause 1.0](../LICENSE). Se permite el uso interno en empresas. La venta del programa requiere autorización aparte, al igual que los productos o servicios de pago cuyo valor deriva total o sustancialmente de sus funciones. Cada componente de terceros conserva su licencia. Para licencias comerciales, contacta con [@YingYingUu](https://t.me/YingYingUu) por Telegram.
