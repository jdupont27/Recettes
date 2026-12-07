using System.Net;
using System.Net.Sockets;

namespace RecipeApp.Infrastructure.Services;

/// <summary>
/// Protection SSRF pour les requêtes vers des URL fournies par les utilisateurs : la connexion
/// n'est permise que vers des adresses IP publiques (vérifiées après résolution DNS, y compris
/// pour chaque redirection). Bloque notamment le réseau privé Fly.io (fdaa::/16) et
/// l'adresse de métadonnées cloud (169.254.169.254).
/// </summary>
public static class ConnexionPublique
{
    public static async ValueTask<Stream> ConnecterAsync(SocketsHttpConnectionContext contexte, CancellationToken annulation)
    {
        var adresses = await Dns.GetHostAddressesAsync(contexte.DnsEndPoint.Host, annulation);
        var permises = adresses.Where(EstPublique).ToList();
        if (permises.Count == 0)
            throw new HttpRequestException($"Adresse non autorisée : {contexte.DnsEndPoint.Host}");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(permises.ToArray(), contexte.DnsEndPoint.Port, annulation);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public static bool EstPublique(IPAddress adresse)
    {
        if (adresse.IsIPv4MappedToIPv6)
            adresse = adresse.MapToIPv4();

        if (IPAddress.IsLoopback(adresse) || adresse.Equals(IPAddress.Any) || adresse.Equals(IPAddress.IPv6Any))
            return false;

        if (adresse.AddressFamily == AddressFamily.InterNetwork)
        {
            var o = adresse.GetAddressBytes();
            return !(o[0] == 0
                || o[0] == 10
                || o[0] == 127
                || (o[0] == 100 && o[1] >= 64 && o[1] <= 127)   // CGNAT
                || (o[0] == 169 && o[1] == 254)                 // lien local / métadonnées cloud
                || (o[0] == 172 && o[1] >= 16 && o[1] <= 31)
                || (o[0] == 192 && o[1] == 168)
                || (o[0] == 192 && o[1] == 0 && o[2] == 0)
                || (o[0] == 198 && (o[1] == 18 || o[1] == 19))
                || o[0] >= 224);                                // multicast et réservé
        }

        if (adresse.AddressFamily == AddressFamily.InterNetworkV6)
        {
            var o = adresse.GetAddressBytes();
            return !(adresse.IsIPv6LinkLocal
                || adresse.IsIPv6SiteLocal
                || adresse.IsIPv6Multicast
                || (o[0] & 0xFE) == 0xFC);                      // fc00::/7 (dont fdaa:: de Fly.io)
        }

        return false;
    }
}
