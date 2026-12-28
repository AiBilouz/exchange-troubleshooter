using System;
using System.Collections.Generic;

namespace ExchangeTroubleshooter.Core
{
    public class ExchangeTest
    {
        public string Name;
        public string Category;
        public string Cmdlet;
        public string Script;      // placeholders: {server} {mailbox}
        public bool NeedsMailbox;
        public override string ToString() { return Category + " - " + Name; }

        public string Build(string server, string mailbox)
        {
            return Script.Replace("{server}", Q(server)).Replace("{mailbox}", Q(mailbox));
        }
        /// <summary>Escapes a value for use inside single quotes (prevents script injection).</summary>
        public static string Q(string s) { return (s ?? "").Replace("'", "''"); }
    }

    public static class TestCatalog
    {
        public static readonly string[] VDirTypes = { "Owa", "Ecp", "WebServices", "Mapi", "Oab", "ActiveSync", "Autodiscover", "PowerShell" };

        public static List<ExchangeTest> All()
        {
            List<ExchangeTest> l = new List<ExchangeTest>();
            l.Add(T("Service health", "Health", "Test-ServiceHealth", "Test-ServiceHealth -Server '{server}'", false));
            l.Add(T("MAPI connectivity (server)", "Connectivity", "Test-MapiConnectivity", "Test-MapiConnectivity -Server '{server}'", false));
            l.Add(T("MAPI connectivity (mailbox)", "Mailbox", "Test-MapiConnectivity", "Test-MapiConnectivity -Identity '{mailbox}'", true));
            l.Add(T("OWA connectivity", "Connectivity", "Test-OwaConnectivity", "Test-OwaConnectivity -ClientAccessServer '{server}' -TrustAnySSLCertificate", false));
            l.Add(T("EWS connectivity", "Connectivity", "Test-WebServicesConnectivity", "Test-WebServicesConnectivity -ClientAccessServer '{server}' -TrustAnySSLCertificate", false));
            l.Add(T("ActiveSync connectivity", "Connectivity", "Test-ActiveSyncConnectivity", "Test-ActiveSyncConnectivity -ClientAccessServer '{server}' -TrustAnySSLCertificate", false));
            l.Add(T("Replication health", "Health", "Test-ReplicationHealth", "Test-ReplicationHealth -Server '{server}'", false));
            l.Add(T("Server component state", "Health", "Get-ServerComponentState", "Get-ServerComponentState -Identity '{server}' | Select Component,State", false));
            l.Add(T("Database copy status", "Health", "Get-MailboxDatabaseCopyStatus", "Get-MailboxDatabaseCopyStatus -Server '{server}' | Select Name,Status,CopyQueueLength,ReplayQueueLength,ContentIndexState", false));
            l.Add(T("Mailbox properties", "Mailbox", "Get-Mailbox", "Get-Mailbox -Identity '{mailbox}' | Select DisplayName,PrimarySmtpAddress,Database,ServerName,RecipientTypeDetails,ArchiveStatus,LitigationHoldEnabled,ProhibitSendQuota", true));
            l.Add(T("Mailbox statistics", "Mailbox", "Get-MailboxStatistics", "Get-MailboxStatistics -Identity '{mailbox}' | Select DisplayName,ItemCount,TotalItemSize,LastLogonTime,Database", true));
            l.Add(T("CAS protocol settings", "Mailbox", "Get-CASMailbox", "Get-CASMailbox -Identity '{mailbox}' | Select Name,MapiEnabled,OWAEnabled,ActiveSyncEnabled,EwsEnabled,ImapEnabled,PopEnabled", true));
            l.Add(T("Mobile devices", "Mailbox", "Get-MobileDevice", "Get-MobileDevice -Mailbox '{mailbox}' | Select DeviceModel,DeviceOS,DeviceAccessState,FirstSyncTime", true));
            l.Add(T("Mailbox permissions", "Mailbox", "Get-MailboxPermission", "Get-MailboxPermission -Identity '{mailbox}' | ? {-not $_.IsInherited} | Select User,AccessRights,Deny", true));
            foreach (string t in VDirTypes)
            {
                string cmd = "Get-" + t + "VirtualDirectory";
                l.Add(T(t + " virtual directory", "VirtualDirectory", cmd,
                    cmd + " -Server '{server}' -ADPropertiesOnly | Select Server,Name,InternalUrl,ExternalUrl,InternalAuthenticationMethods,ExternalAuthenticationMethods", false));
            }
            return l;
        }

        private static ExchangeTest T(string n, string c, string cmd, string s, bool mb)
        {
            return new ExchangeTest { Name = n, Category = c, Cmdlet = cmd, Script = s, NeedsMailbox = mb };
        }

        /// <summary>Builds a Set-xVirtualDirectory command. Only non-empty values are applied.</summary>
        public static string BuildSetVDir(string type, string identity, string internalUrl, string externalUrl)
        {
            bool ok = false;
            foreach (string t in VDirTypes) if (t == type) ok = true;
            if (!ok) throw new ArgumentException("Unknown virtual directory type");
            if (string.IsNullOrEmpty(identity)) throw new ArgumentException("Identity required");
            string s = "Set-" + type + "VirtualDirectory -Identity '" + ExchangeTest.Q(identity) + "' -Confirm:$false";
            if (!string.IsNullOrEmpty(internalUrl)) s += " -InternalUrl '" + ExchangeTest.Q(Validate(internalUrl)) + "'";
            if (!string.IsNullOrEmpty(externalUrl)) s += " -ExternalUrl '" + ExchangeTest.Q(Validate(externalUrl)) + "'";
            if (s.IndexOf("-InternalUrl") < 0 && s.IndexOf("-ExternalUrl") < 0) throw new ArgumentException("Specify an internal and/or external URL");
            return s;
        }

        private static string Validate(string url)
        {
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != "https" && u.Scheme != "http"))
                throw new ArgumentException("Invalid URL: " + url);
            return u.AbsoluteUri;
        }
    }
}
