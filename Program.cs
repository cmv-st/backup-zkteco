// ============================================================================
//  SERVIDOR ADMS BACKUP - ZKTeco  |  Puerto 8081  |  Sin base de datos
// ============================================================================

using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;

Console.OutputEncoding = Encoding.UTF8;
Console.Title = "ADMS Backup - ZKTeco";

const uint ENABLE_QUICK_EDIT_MODE = 0x0040;
const uint ENABLE_EXTENDED_FLAGS = 0x0080;
const int STD_INPUT_HANDLE = -10;

[DllImport("kernel32.dll", SetLastError = true)]
static extern IntPtr GetStdHandle(int nStdHandle);
[DllImport("kernel32.dll")]
static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);
[DllImport("kernel32.dll")]
static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

void DesactivarPausaPorClic()
{
    IntPtr handle = GetStdHandle(STD_INPUT_HANDLE);
    if (GetConsoleMode(handle, out uint mode))
    {
        mode &= ~ENABLE_QUICK_EDIT_MODE;
        mode |= ENABLE_EXTENDED_FLAGS;
        SetConsoleMode(handle, mode);
    }
}
DesactivarPausaPorClic();

string backupPath = Path.Combine(AppContext.BaseDirectory, "backup.json");

// =============================================================================
//  BUCLE PRINCIPAL DEL MENÚ
// =============================================================================
while (true)
{
    // Variables de estado — se reinician en cada iteración
    var empleados = new Dictionary<string, Empleado>();
    var huellas = new Dictionary<string, Huella>();
    bool consultaEnviada = false;
    bool empleadosRecibidos = false;
    bool huellasRecibidas = false;
    var colaComandos = new Queue<string>();
    int totalComandos = 0;
    int confirmados = 0;
    bool modoRestaurar = false;

    // ---- Menú ----
    Console.WriteLine();
    MostrarBanner();
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("  ¿Qué deseas hacer?");
    Console.ResetColor();
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine("  [1] Obtener datos del reloj   (backup desde el reloj → backup.json)");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("  [2] Ver datos guardados        (mostrar contenido de backup.json)");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Magenta;
    Console.WriteLine("  [3] Restaurar datos al reloj   (enviar backup.json → reloj)");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine("  [4] Borrar backup.json         (eliminación permanente)");
    Console.ResetColor();
    Console.ForegroundColor = ConsoleColor.DarkGray;
    Console.WriteLine("  [5] Salir");
    Console.ResetColor();
    Console.WriteLine();
    Console.Write("  Tu opción: ");

    string opcion = Console.ReadLine()?.Trim() ?? "";
    Console.WriteLine();

    // ==================================================================  [1]
    if (opcion == "1")
    {
        CargarDesdeJson(backupPath, empleados, huellas);
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("  MODO OBTENER — esperando conexión del reloj en puerto 8081...");
        Console.ResetColor();
        Console.WriteLine();
    }
    // ==================================================================  [2]
    else if (opcion == "2")
    {
        MostrarBackup(backupPath);
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Presiona cualquier tecla para volver al menú...");
        Console.ResetColor();
        Console.ReadKey();
        Console.Clear();
        continue;
    }
    // ==================================================================  [3]
    else if (opcion == "3")
    {
        CargarDesdeJson(backupPath, empleados, huellas);

        if (empleados.Count == 0 && huellas.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  No hay datos en backup.json. Ejecuta primero la opción 1.");
            Console.ResetColor();
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("  Presiona cualquier tecla para volver al menú...");
            Console.ResetColor();
            Console.ReadKey();
            Console.Clear();
            continue;
        }

        int cmdId = 1;
        foreach (var emp in empleados.Values)
        {
            colaComandos.Enqueue($"C:{cmdId}:DATA UPDATE USERINFO PIN={emp.Pin}\tName={emp.Nombre}\tPri={emp.Privilegio}\tPassword={emp.Password}\tCard={emp.Card}\tGrp=1\tTZ=0000000100000000\tVerify=1");
            cmdId++;
        }
        foreach (var h in huellas.Values)
        {
            if (string.IsNullOrEmpty(h.Template)) continue;
            colaComandos.Enqueue($"C:{cmdId}:DATA UPDATE FINGERTMP PIN={h.Pin}\tFID={h.IndiceDedo}\tValid={(h.Valida ? "1" : "0")}\tTMP={h.Template}");
            cmdId++;
        }

        totalComandos = colaComandos.Count;
        modoRestaurar = true;

        int sinTemplate = huellas.Values.Count(h => string.IsNullOrEmpty(h.Template));
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("  ================================================");
        Console.WriteLine("  MODO RESTAURAR");
        Console.WriteLine($"  Empleados a enviar : {empleados.Count}");
        Console.WriteLine($"  Huellas a enviar   : {colaComandos.Count - empleados.Count}");
        if (sinTemplate > 0)
            Console.WriteLine($"  AVISO: {sinTemplate} huella(s) sin template (no se enviarán)");
        Console.WriteLine($"  Total de comandos  : {totalComandos}");
        Console.WriteLine("  Esperando que el reloj se conecte...");
        Console.WriteLine("  ================================================");
        Console.ResetColor();
        Console.WriteLine();
    }
    // ==================================================================  [4]
    else if (opcion == "4")
    {
        if (!File.Exists(backupPath))
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine("  No existe backup.json, no hay nada que borrar.");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ADVERTENCIA: Se eliminará permanentemente: {backupPath}");
            Console.Write("  ¿Confirmas? (s/N): ");
            Console.ResetColor();
            string confirm = Console.ReadLine()?.Trim().ToLower() ?? "n";

            if (confirm == "s")
            {
                File.Delete(backupPath);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("  backup.json eliminado correctamente.");
                Console.ResetColor();
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Gray;
                Console.WriteLine("  Operación cancelada.");
                Console.ResetColor();
            }
        }
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Presiona cualquier tecla para volver al menú...");
        Console.ResetColor();
        Console.ReadKey();
        Console.Clear();
        continue;
    }
    // ==================================================================  [5]
    else if (opcion == "5")
    {
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Hasta luego.");
        Console.ResetColor();
        break;
    }
    // ==================================================================  INVÁLIDA
    else
    {
        Console.ForegroundColor = ConsoleColor.DarkRed;
        Console.WriteLine($"  Opción '{opcion}' no reconocida. Ingresa un número del 1 al 5.");
        Console.ResetColor();
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("  Presiona cualquier tecla para volver al menú...");
        Console.ResetColor();
        Console.ReadKey();
        Console.Clear();
        continue;
    }

    // ==================================================================
    //  SERVIDOR HTTP — solo llega aquí si opcion == "1" o "3"
    // ==================================================================
    void VerificarYDetener(WebApplication appRef)
    {
        if (!empleadosRecibidos || !huellasRecibidas) return;
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("  ================================================");
        Console.WriteLine($"  BACKUP COMPLETO: {empleados.Count} empleado(s) | {huellas.Count} huella(s)");
        Console.WriteLine($"  Archivo: {backupPath}");
        Console.WriteLine("  Volviendo al menú en 2 segundos...");
        Console.WriteLine("  ================================================");
        Console.ResetColor();
        _ = Task.Run(async () => { await Task.Delay(2000); appRef.Lifetime.StopApplication(); });
    }

    var opciones = new WebApplicationOptions
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    };
    var builder = WebApplication.CreateBuilder(opciones);
    builder.WebHost.UseUrls("http://0.0.0.0:8081");
    builder.Logging.SetMinimumLevel(Microsoft.Extensions.Logging.LogLevel.Warning);
    var app = builder.Build();

    // GET /iclock/getrequest — heartbeat del reloj
    app.MapGet("/iclock/getrequest", async (HttpContext context) =>
    {
        string sn = ObtenerSN(context);
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"[HEARTBEAT] SN={sn}");
        Console.ResetColor();

        if (modoRestaurar)
        {
            if (colaComandos.Count > 0)
            {
                string siguiente = colaComandos.Peek();
                string logCmd = siguiente.Contains("TMP=")
                    ? siguiente[..siguiente.IndexOf("TMP=")] + "TMP=[BIOMETRICO_OCULTO]"
                    : siguiente;
                Console.ForegroundColor = ConsoleColor.Magenta;
                Console.WriteLine($"[RESTAURAR] ({totalComandos - colaComandos.Count + 1}/{totalComandos}): {logCmd}");
                Console.ResetColor();
                await ResponderRaw(context, siguiente);
            }
            else
            {
                await ResponderRaw(context, $"SET TIME {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
        }
        else
        {
            if (!consultaEnviada)
            {
                consultaEnviada = true;
                string cmd = "C:1:DATA QUERY USERINFO";
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"[COMANDO]   -> {sn}: {cmd}");
                Console.ResetColor();
                await ResponderRaw(context, cmd);
            }
            else
            {
                await ResponderRaw(context, $"SET TIME {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            }
        }
    });

    // POST /iclock/cdata — recepción de datos (modo OBTENER)
    app.MapPost("/iclock/cdata", async (HttpContext context) =>
    {
        string sn = ObtenerSN(context);
        string table = context.Request.Query["table"].ToString();
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
        string body = await reader.ReadToEndAsync();

        if (string.IsNullOrEmpty(table)) { await ResponderRaw(context, "OK"); return; }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"[DATOS]     tabla={table} | SN={sn} | bytes={body.Length}");
        Console.ResetColor();

        if (table == "OPERLOG")
        {
            if (body.Contains("USER PIN="))
            {
                int count = ProcesarUsuariosOpLog(body, empleados);
                Console.WriteLine($"  -> [OPERLOG] {count} empleado(s) procesado(s).");
                await GuardarJson(backupPath, empleados, huellas);
                if (count > 0) { empleadosRecibidos = true; VerificarYDetener(app); }
            }
            else if (body.Contains("FP PIN="))
            {
                int count = ProcesarHuellasOpLog(body, huellas);
                Console.WriteLine($"  -> [OPERLOG] {count} huella(s) procesada(s).");
                await GuardarJson(backupPath, empleados, huellas);
                if (count > 0) { huellasRecibidas = true; VerificarYDetener(app); }
            }
            else Console.WriteLine($"  -> [OPERLOG] Evento genérico de {sn} (ignorado).");
        }
        else if (table == "USERINFO" || table == "USER")
        {
            int count = ProcesarUserInfoTabular(body, empleados);
            Console.WriteLine($"  -> [TABULAR] {count} empleado(s) procesado(s).");
            await GuardarJson(backupPath, empleados, huellas);
            if (count > 0) { empleadosRecibidos = true; VerificarYDetener(app); }
        }
        else if (table == "FINGERTMP")
        {
            int count = ProcesarFingerTmpTabular(body, huellas);
            Console.WriteLine($"  -> [TABULAR] {count} huella(s) procesada(s).");
            await GuardarJson(backupPath, empleados, huellas);
            if (count > 0) { huellasRecibidas = true; VerificarYDetener(app); }
        }
        else Console.WriteLine($"  -> Tabla '{table}' ignorada.");

        await ResponderRaw(context, "OK");
    });

    // POST /iclock/devicecmd — confirmación del reloj (modo RESTAURAR)
    app.MapPost("/iclock/devicecmd", async (HttpContext context) =>
    {
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8);
        string body = await reader.ReadToEndAsync();

        string idRaw = "", retCode = "";
        foreach (var p in body.Split('&', '\n', '\r'))
        {
            if (p.StartsWith("ID=")) idRaw = p[3..].Trim();
            if (p.StartsWith("Return=")) retCode = p[7..].Trim();
        }

        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine($"[CONFIRM]   Comando {idRaw} → Return={retCode} ({(retCode == "0" ? "OK" : "ERROR")})");
        Console.ResetColor();

        if (modoRestaurar && colaComandos.Count > 0)
        {
            colaComandos.Dequeue();
            confirmados++;
            Console.WriteLine($"  -> Progreso: {confirmados}/{totalComandos} confirmado(s).");

            if (colaComandos.Count == 0)
            {
                Console.WriteLine();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("  ================================================");
                Console.WriteLine("  RESTAURACIÓN COMPLETA");
                Console.WriteLine($"  {confirmados} comando(s) enviados y confirmados.");
                Console.WriteLine("  Volviendo al menú en 2 segundos...");
                Console.WriteLine("  ================================================");
                Console.ResetColor();
                _ = Task.Run(async () => { await Task.Delay(2000); app.Lifetime.StopApplication(); });
            }
        }

        await ResponderRaw(context, "OK");
    });

    app.MapFallback(async (HttpContext context) => { await ResponderRaw(context, "OK"); });

    Console.ForegroundColor = ConsoleColor.White;
    Console.WriteLine("========================================");
    Console.WriteLine("  SERVIDOR ACTIVO  ->  puerto 8081");
    Console.WriteLine($"  Backup           ->  {backupPath}");
    Console.WriteLine("========================================");

    if (modoRestaurar)
    {
        Console.WriteLine("\n[+] Servidor ADMS escuchando en el puerto 8081.");
        Console.WriteLine("[+] Esperando a que el reloj ZKTeco se conecte para inyectar los datos...");
    }
    else
    {
        Console.WriteLine("\n[+] Servidor ADMS escuchando en el puerto 8081.");
        Console.WriteLine("[+] Esperando a que el reloj ZKTeco se conecte y envíe la data...");
    }
    Console.ResetColor();

    app.Run();

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Gray;
    Console.WriteLine("  Servidor detenido. Presiona cualquier tecla para volver al menú...");
    Console.ResetColor();
    Console.ReadKey();
    Console.Clear();
}

// =============================================================================
//  FUNCIONES LOCALES ESTÁTICAS
// =============================================================================

static string ObtenerSN(HttpContext context)
{
    string sn = context.Request.Query["SN"].ToString();
    if (string.IsNullOrEmpty(sn)) sn = context.Request.Query["sn"].ToString();
    return string.IsNullOrEmpty(sn) ? "DESCONOCIDO" : sn;
}

static async Task ResponderRaw(HttpContext ctx, string mensaje)
{
    try
    {
        ctx.Response.StatusCode = 200;
        ctx.Response.ContentType = "text/plain";
        await ctx.Response.WriteAsync(mensaje);
    }
    catch { }
}

static int ProcesarUsuariosOpLog(string body, Dictionary<string, Empleado> store)
{
    int count = 0;
    foreach (var linea in body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        if (!linea.Contains("USER PIN=")) continue;
        string pin = ExtraerValor(linea, "USER PIN=");
        string name = ExtraerValor(linea, "Name=");
        string priS = ExtraerValor(linea, "Pri=");
        string card = ExtraerValor(linea, "Card=");
        int pri = int.TryParse(priS, out int p) ? p : 0;
        if (string.IsNullOrEmpty(pin)) continue;
        store[pin] = new Empleado { Pin = pin, Nombre = name.ToUpper(), Privilegio = pri, Card = card, Actualizado = DateTime.Now };
        Console.WriteLine($"    [EMPLEADO] PIN={pin} | {name.ToUpper()} | Priv={pri} | Card={card}");
        count++;
    }
    return count;
}

static int ProcesarHuellasOpLog(string body, Dictionary<string, Huella> store)
{
    int count = 0;
    foreach (var linea in body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        if (!linea.Contains("FP PIN=")) continue;
        string pin = ExtraerValor(linea, "FP PIN=");
        string fid = ExtraerValor(linea, "FID=");
        string valid = ExtraerValor(linea, "Valid=");
        string tmp = ExtraerValor(linea, "TMP=");
        if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(tmp)) continue;
        store[$"{pin}_{fid}"] = new Huella { Pin = pin, IndiceDedo = int.TryParse(fid, out int fi) ? fi : 0, Valida = valid == "1", Template = tmp, Actualizado = DateTime.Now };
        Console.WriteLine($"    [HUELLA]   PIN={pin} | Dedo={fid} | Valida={valid} | TMP=[BIOMETRICO_OCULTO]");
        count++;
    }
    return count;
}

static string ExtraerValor(string linea, string key)
{
    try
    {
        int start = linea.IndexOf(key);
        if (start < 0) return "";
        start += key.Length;
        int end = linea.IndexOf('\t', start);
        if (end < 0) end = linea.TrimEnd('\r').Length;
        return linea.Substring(start, end - start).Trim();
    }
    catch { return ""; }
}

static int ProcesarUserInfoTabular(string body, Dictionary<string, Empleado> store)
{
    int count = 0;
    foreach (var linea in body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = linea.TrimEnd('\r').Split('\t');
        if (p.Length < 2) continue;
        string pin = p[0].Trim(); string nombre = p[1].Trim();
        int priv = p.Length > 2 && int.TryParse(p[2].Trim(), out int pr) ? pr : 0;
        string card = p.Length > 4 ? p[4].Trim() : "";
        if (string.IsNullOrEmpty(pin)) continue;
        store[pin] = new Empleado { Pin = pin, Nombre = nombre.ToUpper(), Privilegio = priv, Card = card, Actualizado = DateTime.Now };
        Console.WriteLine($"    [EMPLEADO] PIN={pin} | {nombre.ToUpper()} | Priv={priv} | Card={card}");
        count++;
    }
    return count;
}

static int ProcesarFingerTmpTabular(string body, Dictionary<string, Huella> store)
{
    int count = 0;
    foreach (var linea in body.Split('\n', StringSplitOptions.RemoveEmptyEntries))
    {
        var p = linea.TrimEnd('\r').Split('\t');
        if (p.Length < 5) continue;
        string pin = p[0].Trim(); string fid = p[1].Trim();
        string valid = p[2].Trim(); string tmp = p[4].Trim();
        if (string.IsNullOrEmpty(pin) || string.IsNullOrEmpty(tmp)) continue;
        store[$"{pin}_{fid}"] = new Huella { Pin = pin, IndiceDedo = int.TryParse(fid, out int fi) ? fi : 0, Valida = valid == "1", Template = tmp, Actualizado = DateTime.Now };
        Console.WriteLine($"    [HUELLA]   PIN={pin} | Dedo={fid} | Valida={valid} | TMP=[BIOMETRICO_OCULTO]");
        count++;
    }
    return count;
}

static async Task GuardarJson(string path, Dictionary<string, Empleado> empleados, Dictionary<string, Huella> huellas)
{
    try
    {
        var payload = new BackupPayload
        {
            UltimaActualizacion = DateTime.Now,
            Empleados = [.. empleados.Values],
            Huellas = [.. huellas.Values.Select(h => new HuellaResumen
            {
                Pin = h.Pin, IndiceDedo = h.IndiceDedo, Valida = h.Valida,
                Template = h.Template, Actualizado = h.Actualizado
            })]
        };
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(payload, new JsonSerializerOptions { WriteIndented = true }), Encoding.UTF8);
        Console.ForegroundColor = ConsoleColor.DarkGreen;
        Console.WriteLine($"[JSON]      Backup guardado -> {path}");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[ERROR]     No se pudo guardar backup.json: {ex.Message}");
        Console.ResetColor();
    }
}

static void CargarDesdeJson(string path, Dictionary<string, Empleado> empleados, Dictionary<string, Huella> huellas)
{
    if (!File.Exists(path)) return;
    try
    {
        var payload = JsonSerializer.Deserialize<BackupPayload>(File.ReadAllText(path, Encoding.UTF8));
        if (payload?.Empleados != null)
            foreach (var e in payload.Empleados) empleados[e.Pin] = e;
        if (payload?.Huellas != null)
            foreach (var h in payload.Huellas)
                huellas[$"{h.Pin}_{h.IndiceDedo}"] = new Huella { Pin = h.Pin, IndiceDedo = h.IndiceDedo, Valida = h.Valida, Template = h.Template, Actualizado = h.Actualizado };
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine($"[INICIO]    Backup cargado: {empleados.Count} empleado(s) | {huellas.Count} huella(s).");
        Console.ResetColor();
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"[ADVERTENCIA] No se pudo leer backup.json: {ex.Message}");
        Console.ResetColor();
    }
}

static void MostrarBackup(string path)
{
    if (!File.Exists(path))
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("  No se encontró backup.json. Ejecuta primero la opción 1.");
        Console.ResetColor();
        return;
    }
    try
    {
        var payload = JsonSerializer.Deserialize<BackupPayload>(
            File.ReadAllText(path, Encoding.UTF8),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (payload == null) { Console.WriteLine("  backup.json vacío o inválido."); return; }

        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"  Última actualización: {payload.UltimaActualizacion:dd/MM/yyyy HH:mm:ss}");
        Console.ResetColor();
        Console.WriteLine();

        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"  EMPLEADOS ({payload.Empleados?.Count ?? 0})");
        Console.WriteLine($"  {"PIN",-12} {"Nombre",-35} {"Priv",-6} {"Card",-16} {"Actualizado",-20}");
        Console.WriteLine($"  {new string('-', 93)}");
        Console.ResetColor();
        foreach (var e in payload.Empleados ?? [])
            Console.WriteLine($"  {e.Pin,-12} {e.Nombre,-35} {e.Privilegio,-6} {e.Card,-16} {e.Actualizado:dd/MM/yyyy HH:mm}");

        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Cyan;
        int conTemplate = payload.Huellas?.Count(h => !string.IsNullOrEmpty(h.Template)) ?? 0;
        Console.WriteLine($"  HUELLAS ({payload.Huellas?.Count ?? 0}) — {conTemplate} con template restaurable");
        Console.WriteLine($"  {"PIN",-12} {"Dedo",-6} {"Válida",-8} {"Template",-14} {"Actualizado",-20}");
        Console.WriteLine($"  {new string('-', 62)}");
        Console.ResetColor();
        foreach (var h in payload.Huellas ?? [])
        {
            string tmpInfo = string.IsNullOrEmpty(h.Template) ? "Sin datos" : $"[{h.Template.Length} chars]";
            Console.WriteLine($"  {h.Pin,-12} {h.IndiceDedo,-6} {(h.Valida ? "Sí" : "No"),-8} {tmpInfo,-14} {h.Actualizado:dd/MM/yyyy HH:mm}");
        }
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  Error leyendo backup.json: {ex.Message}");
        Console.ResetColor();
    }
}

static void MostrarBanner()
{
    Console.ForegroundColor = ConsoleColor.DarkCyan;
    Console.WriteLine("========================================");
    Console.WriteLine("  SERVIDOR ADMS BACKUP - ZKTeco        ");
    Console.WriteLine("========================================");
    Console.ResetColor();
}

// =============================================================================
//  CLASES DE DOMINIO
// =============================================================================

class Empleado
{
    public string Pin { get; set; } = "";
    public string Nombre { get; set; } = "";
    public int Privilegio { get; set; }
    public string Password { get; set; } = "";
    public string Card { get; set; } = "";
    public DateTime Actualizado { get; set; }
}

class Huella
{
    public string Pin { get; set; } = "";
    public int IndiceDedo { get; set; }
    public bool Valida { get; set; }
    public string Template { get; set; } = "";
    public DateTime Actualizado { get; set; }
}

class HuellaResumen
{
    public string Pin { get; set; } = "";
    public int IndiceDedo { get; set; }
    public bool Valida { get; set; }
    public string Template { get; set; } = "";
    public DateTime Actualizado { get; set; }
}

class BackupPayload
{
    public DateTime UltimaActualizacion { get; set; }
    public List<Empleado> Empleados { get; set; } = [];
    public List<HuellaResumen> Huellas { get; set; } = [];
}
