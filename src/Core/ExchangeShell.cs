using System;
using System.Collections.Generic;
using System.Collections;
using System.Collections.ObjectModel;
using System.Data;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using System.Net;
using System.Security;
using System.Text;

namespace ExchangeTroubleshooter.Core
{
    public class ShellResult
    {
        public DataTable Table = new DataTable("Result");
        public List<string> Errors = new List<string>();
        public bool RbacDenied;
        public string MissingCmdlet;
    }

    /// <summary>Remote Exchange Management Shell session (Kerberos, /PowerShell endpoint) with RBAC detection.</summary>
    public class ExchangeShell
    {
        private readonly NetworkCredential _cred;
        public ExchangeShell(NetworkCredential cred) { _cred = cred; }

        public ShellResult Run(string server, string script, string requiredCmdlet)
        {
            ShellResult res = new ShellResult();
            Log.Info("EMS [" + server + "] " + script);
            Uri uri = new Uri("http://" + server + "/PowerShell/");
            WSManConnectionInfo ci;
            if (_cred != null)
            {
                SecureString ss = new SecureString();
                foreach (char c in _cred.Password) ss.AppendChar(c);
                string user = string.IsNullOrEmpty(_cred.Domain) ? _cred.UserName : _cred.Domain + "\\" + _cred.UserName;
                ci = new WSManConnectionInfo(uri, "http://schemas.microsoft.com/powershell/Microsoft.Exchange", new PSCredential(user, ss));
            }
            else
            {
                ci = new WSManConnectionInfo(uri, "http://schemas.microsoft.com/powershell/Microsoft.Exchange", (PSCredential)null);
            }
            ci.AuthenticationMechanism = AuthenticationMechanism.Kerberos;
            ci.OpenTimeout = 30000;
            ci.OperationTimeout = 300000;

            using (Runspace rs = RunspaceFactory.CreateRunspace(ci))
            {
                rs.Open();
                if (!string.IsNullOrEmpty(requiredCmdlet))
                {
                    using (Pipeline chk = rs.CreatePipeline("Get-Command " + requiredCmdlet + " -ErrorAction SilentlyContinue"))
                    {
                        if (chk.Invoke().Count == 0)
                        {
                            res.RbacDenied = true;
                            res.MissingCmdlet = requiredCmdlet;
                            res.Errors.Add("RBAC: cmdlet '" + requiredCmdlet + "' is not available to your account. Ask an Exchange admin to assign a management role that includes it (e.g. View-Only Organization Management / Organization Management / Mail Recipients).");
                            Log.Warn("RBAC missing cmdlet " + requiredCmdlet + " on " + server);
                            return res;
                        }
                    }
                }
                using (Pipeline p = rs.CreatePipeline(script))
                {
                    Collection<PSObject> objs;
                    try { objs = p.Invoke(); }
                    catch (RuntimeException rex)
                    {
                        res.Errors.Add(Friendly(rex.Message, res));
                        return res;
                    }
                    foreach (object e in p.Error.ReadToEnd())
                    {
                        string m = e is PSObject ? ((PSObject)e).ToString() : Convert.ToString(e);
                        res.Errors.Add(Friendly(m, res));
                    }
                    Fill(res.Table, objs);
                }
            }
            return res;
        }

        private static string Friendly(string m, ShellResult r)
        {
            if (m == null) return "";
            if (m.IndexOf("not assigned to any management roles", StringComparison.OrdinalIgnoreCase) >= 0
                || m.IndexOf("is not recognized", StringComparison.OrdinalIgnoreCase) >= 0
                || m.IndexOf("access is denied", StringComparison.OrdinalIgnoreCase) >= 0
                || m.IndexOf("insufficient access rights", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                r.RbacDenied = true;
                return "RBAC/permission problem: " + m;
            }
            return m;
        }

        private static void Fill(DataTable t, ICollection<PSObject> objs)
        {
            foreach (PSObject o in objs)
            {
                foreach (PSPropertyInfo pi in o.Properties)
                    if (!t.Columns.Contains(pi.Name)) t.Columns.Add(pi.Name, typeof(string));
            }
            if (t.Columns.Count == 0 && objs.Count > 0) t.Columns.Add("Output", typeof(string));
            foreach (PSObject o in objs)
            {
                DataRow row = t.NewRow();
                bool any = false;
                foreach (PSPropertyInfo pi in o.Properties)
                {
                    try { row[pi.Name] = Str(pi.Value); any = true; } catch { row[pi.Name] = "<unreadable>"; }
                }
                if (!any) row[0] = o.ToString();
                t.Rows.Add(row);
            }
        }

        private static string Str(object v)
        {
            if (v == null) return "";
            PSObject po = v as PSObject;
            if (po != null && po.BaseObject != null) v = po.BaseObject;
            if (v is string) return (string)v;
            IEnumerable en = v as IEnumerable;
            if (en != null)
            {
                StringBuilder sb = new StringBuilder();
                foreach (object x in en) { if (sb.Length > 0) sb.Append("; "); sb.Append(Str(x)); }
                return sb.ToString();
            }
            return Convert.ToString(v);
        }
    }
}
