using Novell.Directory.Ldap;
using System;

class LdapPocProgram
{
    static void Main(string[] args)
    {
        Console.WriteLine("=== POC LDAP com .NET 10 ===\n");

        // Configurações do OpenLDAP direto
        string ldapHost = "localhost";
        int ldapPort = 389;
        string ldapBaseDn = "dc=example,dc=com";
        string ldapAdminDn = "cn=admin,dc=example,dc=com";
        string ldapAdminPassword = "admin123";

        // Configurações do Proxy LDAP
        string proxyHost = "localhost";
        int proxyPort = 1389;

        // Teste 1: Conexão direta com OpenLDAP
        Console.WriteLine("--- Teste 1: Conexão Direta com OpenLDAP ---");
        TestLdapConnection(ldapHost, ldapPort, ldapAdminDn, ldapAdminPassword, ldapBaseDn, "OpenLDAP Direto");

        // Teste 2: Conexão via Proxy LDAP
        Console.WriteLine("\n--- Teste 2: Conexão via Proxy LDAP ---");
        TestLdapConnection(proxyHost, proxyPort, ldapAdminDn, ldapAdminPassword, ldapBaseDn, "Proxy LDAP");

        // Teste 3: Autenticação de usuário específico
        Console.WriteLine("\n--- Teste 3: Autenticação de Usuário ---");
        TestUserAuthentication(ldapHost, ldapPort, "uid=jsilva,ou=users,dc=example,dc=com", "senha123");

        Console.WriteLine("\n=== Testes concluídos ===");
    }

    static void TestLdapConnection(string host, int port, string bindDn, string bindPassword, string baseDn, string connectionName)
    {
        try
        {
            using (var connection = new LdapConnection())
            {
                Console.WriteLine($"Conectando a {connectionName} ({host}:{port})...");
                connection.Connect(host, port);

                Console.WriteLine($"Autenticando como {bindDn}...");
                connection.Bind(bindDn, bindPassword);

                Console.WriteLine("Conexão e autenticação bem-sucedidas!");

                // Buscar todos os usuários
                Console.WriteLine($"\nBuscando usuários em ou=users,{baseDn}...");
                var searchResults = connection.Search(
                    $"ou=users,{baseDn}",
                    LdapConnection.ScopeSub,
                    "(objectClass=inetOrgPerson)",
                    new[] { "uid", "cn", "mail", "sn", "givenName" },
                    false
                );

                int userCount = 0;
                while (searchResults.HasMore())
                {
                    try
                    {
                        var entry = searchResults.Next();
                        userCount++;
                        Console.WriteLine($"\n  Usuário {userCount}:");
                        Console.WriteLine($"    DN: {entry.Dn}");

                        var uid = entry.GetAttribute("uid")?.StringValue;
                        var cn = entry.GetAttribute("cn")?.StringValue;
                        var mail = entry.GetAttribute("mail")?.StringValue;
                        var sn = entry.GetAttribute("sn")?.StringValue;
                        var givenName = entry.GetAttribute("givenName")?.StringValue;

                        if (uid != null) Console.WriteLine($"    UID: {uid}");
                        if (cn != null) Console.WriteLine($"    Nome Completo: {cn}");
                        if (givenName != null) Console.WriteLine($"    Nome: {givenName}");
                        if (sn != null) Console.WriteLine($"    Sobrenome: {sn}");
                        if (mail != null) Console.WriteLine($"    Email: {mail}");
                    }
                    catch (LdapException e)
                    {
                        Console.WriteLine($"    Erro ao processar entrada: {e.Message}");
                    }
                }

                Console.WriteLine($"\nTotal de usuários encontrados: {userCount}");

                // Buscar grupos
                Console.WriteLine($"\nBuscando grupos em ou=groups,{baseDn}...");
                var groupResults = connection.Search(
                    $"ou=groups,{baseDn}",
                    LdapConnection.ScopeSub,
                    "(objectClass=groupOfNames)",
                    new[] { "cn", "description", "member" },
                    false
                );

                int groupCount = 0;
                while (groupResults.HasMore())
                {
                    try
                    {
                        var entry = groupResults.Next();
                        groupCount++;
                        Console.WriteLine($"\n  Grupo {groupCount}:");
                        Console.WriteLine($"    DN: {entry.Dn}");

                        var cn = entry.GetAttribute("cn")?.StringValue;
                        var description = entry.GetAttribute("description")?.StringValue;

                        if (cn != null) Console.WriteLine($"    Nome: {cn}");
                        if (description != null) Console.WriteLine($"    Descrição: {description}");

                        var memberAttr = entry.GetAttribute("member");
                        if (memberAttr != null)
                        {
                            Console.WriteLine($"    Membros:");
                            foreach (string member in memberAttr.StringValueArray)
                            {
                                Console.WriteLine($"      - {member}");
                            }
                        }
                    }
                    catch (LdapException e)
                    {
                        Console.WriteLine($"    Erro ao processar grupo: {e.Message}");
                    }
                }

                Console.WriteLine($"\nTotal de grupos encontrados: {groupCount}");

                connection.Disconnect();
            }
        }
        catch (LdapException e)
        {
            Console.WriteLine($"Erro LDAP: {e.Message}");
            Console.WriteLine($"Código de erro: {e.ResultCode}");
        }
        catch (Exception e)
        {
            Console.WriteLine($"Erro: {e.Message}");
        }
    }

    static void TestUserAuthentication(string host, int port, string userDn, string password)
    {
        try
        {
            using (var connection = new LdapConnection())
            {
                Console.WriteLine($"Tentando autenticar usuário: {userDn}...");
                connection.Connect(host, port);
                connection.Bind(userDn, password);

                Console.WriteLine("Autenticação do usuário bem-sucedida!");

                // Buscar informações do usuário autenticado
                var entry = connection.Read(userDn);
                Console.WriteLine("\nInformações do usuário autenticado:");
                Console.WriteLine($"  DN: {entry.Dn}");

                var cn = entry.GetAttribute("cn")?.StringValue;
                var mail = entry.GetAttribute("mail")?.StringValue;

                if (cn != null) Console.WriteLine($"  Nome: {cn}");
                if (mail != null) Console.WriteLine($"  Email: {mail}");

                connection.Disconnect();
            }
        }
        catch (LdapException e)
        {
            Console.WriteLine($"Erro na autenticação: {e.Message}");
            if (e.ResultCode == LdapException.InvalidCredentials)
            {
                Console.WriteLine("Credenciais inválidas!");
            }
        }
        catch (Exception e)
        {
            Console.WriteLine($"Erro: {e.Message}");
        }
    }
}
