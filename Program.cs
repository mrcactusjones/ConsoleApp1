using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FilamentInventoryDemo
{
    // ---------- Base & Derived Types ---------
    public abstract class Filament
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Brand { get; set; }
        public string Color { get; set; }
        public double Kilograms { get; set; }
        public bool HeatedEnclosure { get; set; }

        [JsonIgnore]
        public abstract string Kind { get; }

        protected Filament() { }

        protected Filament(string brand, string color, double kilograms, bool heatedEnclosure)
        {
            Brand = brand;
            Color = color;
            Kilograms = kilograms;
            HeatedEnclosure = heatedEnclosure;
        }

        public override string ToString() =>
            $"{Kind} | {Brand} | {Color} | {Kilograms:0.###} kg | HeatedEnclosure={HeatedEnclosure} | Id={Id}";
    }

    public sealed class PLA : Filament
    {
        public override string Kind => "PLA";
        public PLA() { }
        public PLA(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    public sealed class ABS : Filament
    {
        public override string Kind => "ABS";
        public ABS() { }
        public ABS(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    public sealed class PETG : Filament
    {
        public override string Kind => "PETG";
        public PETG() { }
        public PETG(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    public sealed class TPU : Filament
    {
        public override string Kind => "TPU";
        public TPU() { }
        public TPU(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    public sealed class ASA : Filament
    {
        public override string Kind => "ASA";
        public ASA() { }
        public ASA(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    public sealed class CarbonFiber : Filament
    {
        public override string Kind => "CarbonFiber";
        public CarbonFiber() { }
        public CarbonFiber(string brand, string color, double kg, bool heated) : base(brand, color, kg, heated) { }
    }

    // ---------- Inventory ----------
    public class FilamentInventory
    {
        private readonly List<Filament> _items = new List<Filament>();
        private readonly HashSet<string> _brands = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Overture", "SUNLU", "eSUN", "Hatchbox", "Inland",
            "Polymaker", "Prusament", "Bambu", "MatterHackers"
        };

        private const string SaveFile = "inventory.json";
        private const string BrandsFile = "brands.json";

        public void AddBrand(string brand)
        {
            if (string.IsNullOrWhiteSpace(brand))
                throw new ArgumentException("Brand name cannot be empty");

            _brands.Add(brand);
            SaveBrands();
        }

        public IReadOnlyList<Filament> Items => _items.AsReadOnly();
        public IReadOnlyCollection<string> Brands => _brands.OrderBy(b => b).ToList().AsReadOnly();

        public Guid Add(Filament roll)
        {
            if (roll == null) throw new ArgumentNullException(nameof(roll));

            // Add brand to the list if not already there
            if (!string.IsNullOrWhiteSpace(roll.Brand))
            {
                _brands.Add(roll.Brand);
            }

            _items.Add(roll);
            Save();
            SaveBrands();
            return roll.Id;
        }

        public bool Remove(Guid id)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Id == id)
                {
                    _items.RemoveAt(i);
                    Save();
                    return true;
                }
            }
            return false;
        }

        public double TotalKg<TFilament>() where TFilament : Filament
        {
            double sum = 0;
            foreach (var f in _items)
                if (f is TFilament) sum += f.Kilograms;
            return sum;
        }

        public double TotalKg(string kind)
        {
            if (string.IsNullOrWhiteSpace(kind)) return 0;
            double sum = 0;
            foreach (var f in _items)
                if (string.Equals(f.Kind, kind, StringComparison.OrdinalIgnoreCase))
                    sum += f.Kilograms;
            return sum;
        }

        public void Save()
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new FilamentConverter() }
            };
            var json = JsonSerializer.Serialize(_items, options);
            File.WriteAllText(SaveFile, json);
            Console.WriteLine("Inventory saved.");
        }

        public void Load()
        {
            LoadBrands();

            if (!File.Exists(SaveFile))
            {
                Console.WriteLine("No save file found. Starting fresh.");
                return;
            }

            try
            {
                var json = File.ReadAllText(SaveFile);
                var options = new JsonSerializerOptions
                {
                    Converters = { new FilamentConverter() }
                };
                var items = JsonSerializer.Deserialize<List<Filament>>(json, options);
                _items.Clear();
                _items.AddRange(items);

                // Add any brands from loaded items
                foreach (var item in items)
                {
                    if (!string.IsNullOrWhiteSpace(item.Brand))
                    {
                        _brands.Add(item.Brand);
                    }
                }

                Console.WriteLine($"Loaded {_items.Count} items from inventory.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading inventory: {ex.Message}");
            }
        }

        private void SaveBrands()
        {
            try
            {
                var json = JsonSerializer.Serialize(_brands.OrderBy(b => b).ToList(), new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(BrandsFile, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving brands: {ex.Message}");
            }
        }

        private void LoadBrands()
        {
            if (!File.Exists(BrandsFile)) return;

            try
            {
                var json = File.ReadAllText(BrandsFile);
                var brands = JsonSerializer.Deserialize<List<string>>(json);
                foreach (var brand in brands)
                {
                    _brands.Add(brand);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading brands: {ex.Message}");
            }
        }

        public void PrintAll()
        {
            Console.WriteLine("=== Inventory ===");
            foreach (var f in _items) Console.WriteLine(f);
        }
    }

    // Custom JSON converter to handle polymorphism
    public class FilamentConverter : JsonConverter<Filament>
    {
        public override Filament Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            var root = doc.RootElement;

            var kind = root.GetProperty("Kind").GetString();
            var id = root.GetProperty("Id").GetGuid();
            var brand = root.TryGetProperty("Brand", out var brandProp) ? brandProp.GetString() : "Unknown";
            var color = root.GetProperty("Color").GetString();
            var kg = root.GetProperty("Kilograms").GetDouble();
            var heated = root.GetProperty("HeatedEnclosure").GetBoolean();

            Filament filament = kind switch
            {
                "PLA" => new PLA(brand, color, kg, heated),
                "ABS" => new ABS(brand, color, kg, heated),
                "PETG" => new PETG(brand, color, kg, heated),
                "TPU" => new TPU(brand, color, kg, heated),
                "ASA" => new ASA(brand, color, kg, heated),
                "CarbonFiber" => new CarbonFiber(brand, color, kg, heated),
                _ => throw new JsonException($"Unknown filament type: {kind}")
            };

            filament.Id = id;
            return filament;
        }

        public override void Write(Utf8JsonWriter writer, Filament value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();
            writer.WriteString("Kind", value.Kind);
            writer.WriteString("Id", value.Id);
            writer.WriteString("Brand", value.Brand ?? "Unknown");
            writer.WriteString("Color", value.Color);
            writer.WriteNumber("Kilograms", value.Kilograms);
            writer.WriteBoolean("HeatedEnclosure", value.HeatedEnclosure);
            writer.WriteEndObject();
        }
    }

    // ---------- Web Server ----------
    class WebServer
    {
        private HttpListener _listener;
        private FilamentInventory _inventory;

        public WebServer(FilamentInventory inventory)
        {
            _inventory = inventory;
            _listener = new HttpListener();
            // Use loopback address and port 8081 to avoid http.sys reservations on some machines
            _listener.Prefixes.Add("http://127.0.0.1:8081/");
        }

        public void Start()
        {
            _listener.Start();
            var prefix = _listener.Prefixes.Cast<string>().FirstOrDefault() ?? "http://localhost:8081/";
            Console.WriteLine($"Server running at {prefix}");
            Console.WriteLine($"Open your browser and go to: {prefix}");
            Console.WriteLine("Press Ctrl+C to stop.\n");

            while (true)
            {
                var context = _listener.GetContext();
                HandleRequest(context);
            }
        }

        private void HandleRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;

            // Enable CORS
            response.AddHeader("Access-Control-Allow-Origin", "*");
            response.AddHeader("Access-Control-Allow-Methods", "GET, POST, DELETE");
            response.AddHeader("Access-Control-Allow-Headers", "Content-Type");

            try
            {
                if (request.HttpMethod == "OPTIONS")
                {
                    response.StatusCode = 200;
                    response.Close();
                    return;
                }

                if (request.Url.AbsolutePath == "/")
                {
                    ServeHtmlFile(response);
                }
                else if (request.Url.AbsolutePath == "/api/inventory" && request.HttpMethod == "GET")
                {
                    GetInventory(response);
                }
                else if (request.Url.AbsolutePath == "/api/brands" && request.HttpMethod == "GET")
                {
                    GetBrands(response);
                }
                else if (request.Url.AbsolutePath == "/api/filament" && request.HttpMethod == "POST")
                {
                    AddFilament(request, response);
                }
                else if (request.Url.AbsolutePath.StartsWith("/api/filament/") && request.HttpMethod == "DELETE")
                {
                    RemoveFilament(request, response);
                }
                else if (request.Url.AbsolutePath == "/api/brand" && request.HttpMethod == "POST")
                {
                    AddBrand(request, response);
                }
                else
                {
                    response.StatusCode = 404;
                    response.Close();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error handling request: {ex.Message}");
                response.StatusCode = 500;
                response.Close();
            }
        }

        private void ServeHtmlFile(HttpListenerResponse response)
        {
            if (!File.Exists("filament.html"))
            {
                response.StatusCode = 404;
                var error = Encoding.UTF8.GetBytes("filament.html not found. Make sure it's in the same folder as the .exe");
                response.OutputStream.Write(error, 0, error.Length);
                response.Close();
                return;
            }

            var html = File.ReadAllText("filament.html");
            var buffer = Encoding.UTF8.GetBytes(html);
            response.ContentType = "text/html";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();
        }

        private void GetInventory(HttpListenerResponse response)
        {
            var json = JsonSerializer.Serialize(_inventory.Items, new JsonSerializerOptions
            {
                WriteIndented = true,
                Converters = { new FilamentConverter() }
            });

            var buffer = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();

            Console.WriteLine("Sent inventory data to browser");
        }

        private void GetBrands(HttpListenerResponse response)
        {
            var json = JsonSerializer.Serialize(_inventory.Brands, new JsonSerializerOptions { WriteIndented = true });

            var buffer = Encoding.UTF8.GetBytes(json);
            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();

            Console.WriteLine("Sent brands list to browser");
        }

        private void AddFilament(HttpListenerRequest request, HttpListenerResponse response)
        {
            using var reader = new StreamReader(request.InputStream);
            var json = reader.ReadToEnd();
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

            var kind = data["kind"].GetString();
            var brand = data["brand"].GetString();
            var color = data["color"].GetString();
            var kg = data["kilograms"].GetDouble();
            var heated = data["heatedEnclosure"].GetBoolean();

            Filament filament = kind switch
            {
                "PLA" => new PLA(brand, color, kg, heated),
                "ABS" => new ABS(brand, color, kg, heated),
                "PETG" => new PETG(brand, color, kg, heated),
                "TPU" => new TPU(brand, color, kg, heated),
                "ASA" => new ASA(brand, color, kg, heated),
                "CarbonFiber" => new CarbonFiber(brand, color, kg, heated),
                _ => throw new Exception($"Unknown filament type: {kind}")
            };

            var id = _inventory.Add(filament);
            Console.WriteLine($"Added: {filament}");

            var resultJson = JsonSerializer.Serialize(new { success = true, id = id });
            var buffer = Encoding.UTF8.GetBytes(resultJson);
            response.ContentType = "application/json";
            response.ContentLength64 = buffer.Length;
            response.OutputStream.Write(buffer, 0, buffer.Length);
            response.Close();
        }

        private void RemoveFilament(HttpListenerRequest request, HttpListenerResponse response)
        {
            var path = request.Url?.AbsolutePath ?? "";
            var idStr = path.Substring(path.LastIndexOf('/') + 1);

            if (Guid.TryParse(idStr, out var id))
            {
                var removed = _inventory.Remove(id);
                Console.WriteLine(removed ? $"Removed filament with ID: {id}" : $"ID not found: {id}");

                var resultJson = JsonSerializer.Serialize(new { success = removed });
                var buffer = Encoding.UTF8.GetBytes(resultJson);
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            else
            {
                response.StatusCode = 400;
            }

            response.Close();
        }

        private void AddBrand(HttpListenerRequest request, HttpListenerResponse response)
        {
            try
            {
                using var reader = new StreamReader(request.InputStream);
                var json = reader.ReadToEnd();
                var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);

                if (!data.TryGetValue("name", out var brandElement))
                {
                    throw new Exception("Brand name is required");
                }

                var brandName = brandElement.GetString();
                if (string.IsNullOrWhiteSpace(brandName))
                {
                    throw new Exception("Brand name cannot be empty");
                }

                _inventory.AddBrand(brandName);

                Console.WriteLine($"Added new brand: {brandName}");

                var resultJson = JsonSerializer.Serialize(new { success = true });
                var buffer = Encoding.UTF8.GetBytes(resultJson);
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error adding brand: {ex.Message}");
                var errorJson = JsonSerializer.Serialize(new { success = false, error = ex.Message });
                var buffer = Encoding.UTF8.GetBytes(errorJson);
                response.ContentType = "application/json";
                response.ContentLength64 = buffer.Length;
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            finally
            {
                response.Close();
            }
        }
    }

    // ---------- Main Program ----------
    class Program
    {
        static void Main()
        {
            var inv = new FilamentInventory();
            inv.Load();

            // Add some sample data if inventory is empty
            if (inv.Items.Count == 0)
            {
                Console.WriteLine("No inventory found. Adding sample data...");
                inv.Add(new PLA("Overture", "Scarlet Red", 0.72, false));
                inv.Add(new PETG("SUNLU", "Black", 0.40, false));
                inv.Add(new PETG("eSUN", "Clear", 0.90, false));
                inv.Add(new ABS("Hatchbox", "White", 0.65, true));
                inv.Add(new CarbonFiber("Bambu", "Onyx", 0.25, true));
                inv.Add(new TPU("Inland", "Neon Green", 0.30, false));
                inv.Add(new ASA("Prusament", "Silver", 0.80, true));
            }

            inv.PrintAll();
            Console.WriteLine();

            var server = new WebServer(inv);
            server.Start();
        }
    }
}