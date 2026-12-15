using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;

// SETS WHERE THE HOST LISTENS FOR PLAYERS, AND WHICH ADDRESS A CLIENT CONNECTS TO.
// THE NETWORK MANAGER PREFAB HAS BOTH SET TO 127.0.0.1, WHICH ONLY WORKS FOR PLAYERS ON THE SAME PC (E.G. PARRELSYNC)
public static class Utility_NetworkConnection
{
    // "0.0.0.0" MEANS "LISTEN ON EVERY NETWORK CARD", SO PLAYERS ON OTHER PCS CAN REACH THE HOST
    private const string listenOnAllNetworkCards = "0.0.0.0";

    // CALL THIS BEFORE "StartHost"
    public static void SetHostToAcceptPlayersFromOtherPCs()
    {
        UnityTransport transport = GetTransport();

        if (transport == null) return;

        transport.SetConnectionData(transport.ConnectionData.Address, transport.ConnectionData.Port, listenOnAllNetworkCards);
    }

    // CALL THIS BEFORE "StartClient". THE ADDRESS MUST BE AN IP ADDRESS (E.G. 192.168.1.20), NOT A NAME.
    // IF NO ADDRESS IS GIVEN, WE KEEP THE ONE ON THE NETWORK MANAGER (127.0.0.1, FOR TESTING ON ONE PC)
    public static void SetHostAddressToJoin(string hostAddress)
    {
        if (string.IsNullOrWhiteSpace(hostAddress)) return;

        UnityTransport transport = GetTransport();

        if (transport == null) return;

        transport.SetConnectionData(hostAddress.Trim(), transport.ConnectionData.Port, transport.ConnectionData.ServerListenAddress);
    }

    private static UnityTransport GetTransport()
    {
        if (NetworkManager.Singleton == null) return null;

        UnityTransport transport = NetworkManager.Singleton.NetworkConfig.NetworkTransport as UnityTransport;

        if (transport == null)
        {
            Debug.LogError("The NetworkManager does not use a UnityTransport, so the connection address could not be set");
        }

        return transport;
    }
}
