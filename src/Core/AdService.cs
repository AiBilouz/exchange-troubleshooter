using System;
using System.Collections.Generic;
using System.DirectoryServices;
using System.Net;

namespace ExchangeTroubleshooter.Core
{
    public class ExchangeServerInfo
    {
        public bool Selected { get; set; }
        public string Name { get; set; }
        public string Fqdn { get; set; }
        public string Roles { get; set; }
        public string Version { get; set; }
        public string Site { get; set; }
        public string InstallPath { get; set; }
        public string Reachable { get; set; }
        public override string ToString() { return Fqdn ?? Name; }
    }

    public class UserInfo
    {
        public string Sam, Display, Mail, Upn;
    }

    /// <summary>Active Directory access: Exchange server discovery and user lookup.</summary>
    public class AdService
    {
        private readonly NetworkCredential _cred;
        public AdService(NetworkCredential cred) { _cred = cred; }

        private DirectoryEntry Entry(string path)
        {
            if (_cred == null) return new DirectoryEntry(path);
            return new DirectoryEntry(path, _cred.UserName, _cred.Password, AuthenticationTypes.Secure);
        }

        public string DomainName()
        {
            using (DirectoryEntry root = Entry("LDAP://RootDSE"))
                return Convert.ToString(root.Properties["defaultNamingContext"].Value);
        }

        public List<ExchangeServerInfo> DiscoverExchangeServers()
        {
            List<ExchangeServerInfo> result = new List<ExchangeServerInfo>();
            string cfg;
            using (DirectoryEntry root = Entry("LDAP://RootDSE"))
                cfg = Convert.ToString(root.Properties["configurationNamingContext"].Value);
            Log.Info("AD configuration NC: " + cfg);

            using (DirectoryEntry de = Entry("LDAP://" + cfg))
            using (DirectorySearcher ds = new DirectorySearcher(de))
            {
                ds.Filter = "(objectCategory=msExchExchangeServer)";
                ds.PageSize = 500;
                ds.PropertiesToLoad.AddRange(new string[] { "name", "dNSHostName", "serialNumber", "msExchCurrentServerRoles",
                    "msExchInstallPath", "distinguishedName", "networkAddress" });
                foreach (SearchResult r in ds.FindAll())
                {
                    ExchangeServerInfo s = new ExchangeServerInfo();
                    s.Name = Get(r, "name");
                    s.Fqdn = Get(r, "dNSHostName");
                    if (string.IsNullOrEmpty(s.Fqdn) && r.Properties["networkAddress"].Count > 0)
                    {
                        foreach (object o in r.Properties["networkAddress"])
                        {
                            string v = Convert.ToString(o);
                            if (v.StartsWith("ncacn_ip_tcp:", StringComparison.OrdinalIgnoreCase)) s.Fqdn = v.Substring(13);
                        }
                    }
                    if (string.IsNullOrEmpty(s.Fqdn)) s.Fqdn = s.Name;
                    s.Version = Get(r, "serialNumber");
                    s.InstallPath = Get(r, "msExchInstallPath");
                    int roles = 0;
                    int.TryParse(Get(r, "msExchCurrentServerRoles"), out roles);
                    s.Roles = RolesToText(roles);
                    string dn = Get(r, "distinguishedName");
                    int i = dn.IndexOf("CN=Servers,", StringComparison.OrdinalIgnoreCase);
                    s.Site = i > 0 ? "" : "";
                    result.Add(s);
                }
            }
            Log.Info("Discovered " + result.Count + " Exchange server(s)");
            return result;
        }

        public static string RolesToText(int r)
        {
            List<string> l = new List<string>();
            if ((r & 2) != 0) l.Add("Mailbox");
            if ((r & 4) != 0) l.Add("ClientAccess");
            if ((r & 16) != 0) l.Add("UM");
            if ((r & 32) != 0) l.Add("HubTransport");
            if ((r & 64) != 0) l.Add("Edge");
            return l.Count == 0 ? "Unknown" : string.Join(",", l.ToArray());
        }

        public UserInfo FindUser(string text)
        {
            string cleaned = text.Replace("\\", "\\5c").Replace("*", "").Replace("(", "").Replace(")", "");
            string dom;
            using (DirectoryEntry root = Entry("LDAP://RootDSE"))
                dom = Convert.ToString(root.Properties["defaultNamingContext"].Value);
            using (DirectoryEntry de = Entry("LDAP://" + dom))
            using (DirectorySearcher ds = new DirectorySearcher(de))
            {
                ds.Filter = "(&(objectCategory=person)(objectClass=user)(|(sAMAccountName=" + cleaned + ")(userPrincipalName=" + cleaned + ")(mail=" + cleaned + ")))";
                ds.PropertiesToLoad.AddRange(new string[] { "sAMAccountName", "displayName", "mail", "userPrincipalName" });
                SearchResult r = ds.FindOne();
                if (r == null) return null;
                return new UserInfo { Sam = Get(r, "sAMAccountName"), Display = Get(r, "displayName"), Mail = Get(r, "mail"), Upn = Get(r, "userPrincipalName") };
            }
        }

        private static string Get(SearchResult r, string p)
        {
            return r.Properties[p].Count > 0 ? Convert.ToString(r.Properties[p][0]) : "";
        }
    }
}
