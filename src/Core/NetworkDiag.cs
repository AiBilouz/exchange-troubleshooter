using System;
using System.Collections.Generic;
using System.DirectoryServices;
using System.DirectoryServices.ActiveDirectory;
using System.IO;
using System.Management.Automation;
using System.Management.Automation.Remoting;
using System.Management.Automation.Runspaces;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace ExchangeTroubleshooter.Core
{
    public class NetResult
    {
        public string Check;
        public bool Ok;
        public string Detail;
    }

    /// <summary>Network probing and translation of low level exceptions to friendly messages.</summary>
    public static class NetworkDiag
    {
        /// <summary>Converts any exception into a user-friendly explanation (network, AD, RBAC, IO).</summary>
        public static string Explain(Exception ex)
        {
            if (ex == null) return "Unknown error";
            AggregateException agg = ex as AggregateException;
            if (agg != null && agg.InnerExceptions.Count > 0) return Explain(agg.InnerExceptions[0]);

            SocketException se = FindInner<SocketException>(ex);
            if (se != null)
            {
                switch (se.SocketErrorCode)
                {
                    case SocketError.HostNotFound:
                    case SocketError.NoData:
                    case SocketError.TryAgain:
                        return "DNS failure: host name could not be resolved. Check the FQDN and DNS servers. (" + se.Message + ")";
                    case SocketError.TimedOut:
                        return "Network timeout: host did not answer. Check firewall / routing. (" + se.Message + ")";
                    case SocketError.ConnectionRefused:
                        return "Connection refused: the service is not listening on that port. (" + se.Message + ")";
                    case SocketError.NetworkUnreachable:
                    case SocketError.HostUnreachable:
                        return "Network unreachable: no route to host. (" + se.Message + ")";
                    default:
                        return "Network error " + se.SocketErrorCode + ": " + se.Message;
                }
            }
            WebException we = FindInner<WebException>(ex);
            if (we != null) return "HTTP/Web error (" + we.Status + "): " + we.Message;

            PSRemotingTransportException pt = FindInner<PSRemotingTransportException>(ex);
            if (pt != null)
                return "Remote PowerShell connection failed (network/auth/SSL). Verify the server is reachable on http(s)://server/PowerShell and the account is allowed. Detail: " + pt.Message;

            if (FindInner<UnauthorizedAccessException>(ex) != null)
                return "Access denied. The account lacks permission (admin share / RBAC / AD). " + ex.Message;
            if (FindInner<DirectoryServicesCOMException>(ex) != null || FindInner<ActiveDirectoryOperationException>(ex) != null
                || FindInner<ActiveDirectoryObjectNotFoundException>(ex) != null)
                return "Active Directory error: " + ex.Message + " (is the machine domain-joined and a DC reachable?)";
            COMException com = FindInner<COMException>(ex);
            if (com != null) return "Active Directory/COM error 0x" + com.ErrorCode.ToString("X") + ": " + com.Message;
            if (FindInner<DirectoryNotFoundException>(ex) != null || FindInner<IOException>(ex) != null)
                return "File/Share error (network path unavailable or no access): " + ex.Message;
            return ex.GetType().Name + ": " + ex.Message;
        }

        public static T FindInner<T>(Exception ex) where T : Exception
        {
            while (ex != null)
            {
                T t = ex as T;
                if (t != null) return t;
                ex = ex.InnerException;
            }
            return null;
        }

        public static bool TcpProbe(string host, int port, int timeoutMs, out string detail)
        {
            try
            {
                using (TcpClient c = new TcpClient())
                {
                    IAsyncResult ar = c.BeginConnect(host, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) { detail = "timeout after " + timeoutMs + " ms"; return false; }
                    c.EndConnect(ar);
                    detail = "connected";
                    return true;
                }
            }
            catch (Exception ex) { detail = Explain(ex); return false; }
        }

        /// <summary>Runs DNS, ICMP-free TCP checks for 443 (HTTPS), 80, 5985 (WinRM), 445 (SMB log share).</summary>
        public static List<NetResult> Diagnose(string host)
        {
            List<NetResult> list = new List<NetResult>();
            NetResult dns = new NetResult { Check = "DNS resolve" };
            try
            {
                IPAddress[] ips = Dns.GetHostAddresses(host);
                dns.Ok = ips.Length > 0;
                List<string> s = new List<string>();
                foreach (IPAddress ip in ips) s.Add(ip.ToString());
                dns.Detail = string.Join(", ", s.ToArray());
            }
            catch (Exception ex) { dns.Ok = false; dns.Detail = Explain(ex); }
            list.Add(dns);
            if (!dns.Ok) return list;

            int[] ports = { 443, 80, 445, 5985 };
            string[] names = { "HTTPS 443", "HTTP 80", "SMB 445 (log share)", "WinRM 5985" };
            for (int i = 0; i < ports.Length; i++)
            {
                string d;
                bool ok = TcpProbe(host, ports[i], 3000, out d);
                list.Add(new NetResult { Check = names[i], Ok = ok, Detail = d });
            }
            return list;
        }
    }
}
