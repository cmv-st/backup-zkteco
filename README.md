# Manual de Usuario: Servidor de Backup ZKTeco (ADMS Local)

Este software es una herramienta de consola diseñada para extraer un clon completo, visualizar y restaurar empleados y huellas de un reloj biométrico ZKTeco hacia un archivo JSON en una computadora local, valiéndose del protocolo ADMS. 

> **IMPORTANTE: Diseño 1 a 1**
> Este servidor de backup está pensado para trabajar con **1 solo reloj conectado a la vez**. Intentar sincronizar múltiples relojes de forma simultánea podría mezclar sus datos en el archivo final.

---

## 1. Puesta en marcha en un Computador Nuevo

### Opción A: Ejecutable Portátil (Recomendado para Producción)
Si no quieres instalar .NET en los computadores donde vayas a operar, compila la aplicación para que contenga todo lo necesario en un solo archivo `.exe`:
1. En tu PC de desarrollo, abre la terminal en la carpeta del proyecto (`C:\Backup_Reloj`) y ejecuta:
   ```bash
   dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
   ```
2. Esto generará un archivo `.exe` en `bin\Release\net8.0\win-x64\publish\`.
3. Solo copia ese `.exe` a tu pendrive o al PC de destino y ejecútalo con doble clic.

### Opción B: Ejecutar desde el Código Fuente
1. Instala el **.NET 8.0 SDK**.
2. Copia tu carpeta de código al nuevo computador y ejecuta en la terminal: `dotnet run`

---

## 2. Configuración del Firewall de Windows (¡Muy Importante!)

Para que el reloj pueda comunicarse con tu computador, debes permitir el tráfico entrante por el puerto **8081**. De lo contrario, Windows Defender bloqueará la conexión del reloj.

### Forma Rápida (Consola como Administrador)
Abre **PowerShell como Administrador** y pega el siguiente comando para abrir el puerto al instante:
```powershell
New-NetFirewallRule -DisplayName "ZKTeco ADMS Backup Port" -Direction Inbound -LocalPort 8081 -Protocol TCP -Action Allow -Profile Any
```

### Forma Manual
1. Presiona Inicio en Windows y busca **"Firewall de Windows Defender con seguridad avanzada"**.
2. En el panel izquierdo, haz clic en **Reglas de entrada**.
3. A la derecha, haz clic en **Nueva regla...**
4. Selecciona **Puerto** y dale a Siguiente.
5. Elige **TCP** y en *Puertos locales específicos* escribe **`8081`**.
6. Selecciona **Permitir la conexión**.
7. Deja marcadas las 3 casillas (Dominio, Privado, Público).
8. Ponle un nombre fácil (ej: `ZKTeco ADMS Backup`) y finaliza.

---

## 3. Configurar el Reloj ZKTeco para conectarse

Para que el reloj hable con el sistema en modo "Obtener" o "Restaurar", debes configurar el ADMS (Cloud Server) hacia la IP (IPv4) del PC que ejecuta este programa.

1. **Averigua la IP de tu PC:** En la consola, ejecuta `ipconfig` y busca la **Dirección IPv4** (ej: `192.168.1.50`). *Sugerencia: PC y reloj deben estar en la misma red.*
2. **Entra al Menú del Reloj:** Presione el boton de menu (usa huella de admin si la pide).
3. **Ve a Red o Comunicación:** Generalmente llamado `Comm.` o `Red`.
4. **Configuración de Servidor en la Nube / ADMS:**
   - **Dirección del Servidor:** Ingresa la IP de tu PC (ej: `192.168.1.50`).
   - **Puerto del Servidor:** Pon **`8081`**.
   - **Activar Nombre de Dominio:** Apagado (OFF).
5. **Acepta y Reinicia (A veces necesario):** Verás un ícono de un servidor o de un planeta en la pantalla principal. Cuando la conexión es exitosa, el ícono dejará de tener una equis roja o se quedará estático.

---

## 4. Modo de Uso del Menú

Al iniciar el software verás un menú principal. Cualquier acción te retornará a este menú al finalizar.

- **[1] Obtener datos del reloj:**
  Extrae TODA la base de datos de usuarios (con privilegios y tarjetas) y huellas.
  Si el reloj y el firewall están bien configurados, a los pocos segundos el reloj sincronizará todo su contenido y escucharás "ruido" en consola, guardando los datos en `backup.json` y emitiendo un resumen verde (`BACKUP COMPLETO`).

- **[2] Ver datos guardados:**
  Muestra en consola el contenido del archivo local `backup.json` con una tabla ordenada: PIN, Nombre, Privilegio (Ej: 2 o 14 son Administradores) y el estado de sus huellas.

- **[3] Restaurar datos al reloj:**
  Te permite enviar la base de datos grabada en `backup.json` hacia un reloj (ej: un reloj nuevo para otra sucursal).
  Pone en cola todas las huellas y usuarios y espera pacientemente al reloj. Cuando el reloj se conecta, le inyecta la información 1 a 1 de forma ultrarrápida (parpadeará en fucsia confirmando los éxitos de cada comando).

- **[4] Borrar backup.json:**
  Elimina el archivo si salió corrupto o si quieres extraer un respaldo diferente sin mezclarlo con el actual.

- **[5] Salir:**
  Apaga el servidor web seguro de fondo y cierra el software por completo.
