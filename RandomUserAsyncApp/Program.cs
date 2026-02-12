using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace RandomUserAsyncApp
{
  
    public class RandomUserResponse
    {
        public List<User>? results { get; set; }
    }

    public class User
    {
        public Name? name { get; set; }
        public string? gender { get; set; }
        public string? email { get; set; }
        public Location? location { get; set; }
    }

    public class Name
    {
        public string? title { get; set; }
        public string? first { get; set; }
        public string? last { get; set; }
    }

    public class Location
    {
        public string? country { get; set; }
    }

    public interface IUserService
    {
        Task<User?> GetRandomUserAsync();
    }

    public class RandomUserService : IUserService
    {
        private readonly HttpClient _httpClient;

        public RandomUserService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        public async Task<User?> GetRandomUserAsync()
        {
            int intentos = 0;

            while (intentos < 3)
            {
                try
                {
                    var response = await _httpClient.GetAsync("https://randomuser.me/api/");
                    response.EnsureSuccessStatusCode();

                    var json = await response.Content.ReadAsStringAsync();

                    var data = JsonSerializer.Deserialize<RandomUserResponse>(
                        json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                    return data?.results?[0];
                }
                catch
                {
                    intentos++;
                    if (intentos == 3)
                        return null;
                }
            }

            return null;
        }
    }
    class Program
    {
        static async Task Main(string[] args)
        {
            using HttpClient httpClient = new HttpClient();
            IUserService userService = new RandomUserService(httpClient);

            bool continuar = true;

            while (continuar)
            {
                Console.Write("¿Cuántos usuarios aleatorios deseas obtener? ");
                if (!int.TryParse(Console.ReadLine(), out int cantidad) || cantidad <= 0)
                {
                    Console.WriteLine("Número inválido.\n");
                    continue;
                }

                Console.WriteLine("\nObteniendo usuarios...\n");

                var tareas = new List<Task<User?>>();
                for (int i = 0; i < cantidad; i++)
                {
                    tareas.Add(userService.GetRandomUserAsync());
                }

                int completados = 0;

                while (tareas.Count > 0)
                {
                    var tareaTerminada = await Task.WhenAny(tareas);
                    tareas.Remove(tareaTerminada);

                    var user = await tareaTerminada;
                    completados++;

                    if (user != null)
                    {
                        Console.WriteLine($"Usuario {completados}/{cantidad}");
                        Console.WriteLine($"Nombre: {user.name?.title} {user.name?.first} {user.name?.last}");
                        Console.WriteLine($"Género: {user.gender}");
                        Console.WriteLine($"Correo: {user.email}");
                        Console.WriteLine($"País: {user.location?.country}");
                        Console.WriteLine("-----------------------------------");
                    }
                    else
                    {
                        Console.WriteLine("Error al obtener un usuario después de varios intentos.");
                    }

                    Console.WriteLine($"Progreso: {completados} de {cantidad} completados.\n");
                }

                Console.Write("¿Deseas buscar más usuarios? (s/n): ");
                continuar = Console.ReadLine()?.ToLower() == "s";
                Console.WriteLine();
            }
        }
    }
}