# POC OpenLDAP, ProxyLDAP e .NET 9

Prova de conceito demonstrando a integração entre OpenLDAP, ProxyLDAP e uma aplicação console .NET 9.

## Estrutura do Projeto

```
poc-ldap/
├── docker-compose.yml          # Configuração dos containers
├── ldap-custom/                # Configurações do OpenLDAP
│   ├── Dockerfile
│   ├── startup.sh              # Script de inicialização
│   └── ldif/                   # Arquivos LDIF para popular o LDAP
│       ├── 01-base-structure.ldif
│       ├── 02-users.ldif
│       └── 03-groups.ldif
├── proxy/                      # Configurações do ProxyLDAP
│   ├── Dockerfile
│   └── ldif/
│       └── 01-proxy-combined.ldif
└── LdapPocApp/                 # Aplicação console .NET 9
    ├── LdapPocApp.csproj
    └── Program.cs
```

## Componentes

### 1. OpenLDAP
- Porta: 389
- Domínio: dc=example,dc=com
- Admin DN: cn=admin,dc=example,dc=com
- Admin Password: admin123

### 2. Proxy LDAP
- Porta: 1389
- Redireciona para o OpenLDAP principal
- Admin Password: proxy123

### 3. phpLDAPadmin (Interface Web)
- Porta: 8080
- Acesso: http://localhost:8080

### 4. Aplicação .NET 9
- Testa conexão direta com OpenLDAP
- Testa conexão via Proxy LDAP
- Autentica usuários
- Lista usuários e grupos

## Usuários de Teste

| UID | Nome | Email | Senha |
|-----|------|-------|-------|
| jsilva | João Silva | joao.silva@example.com | senha123 |
| mcarvalho | Maria Carvalho | maria.carvalho@example.com | senha456 |
| psantos | Pedro Santos | pedro.santos@example.com | senha789 |

## Grupos de Teste

- **developers**: jsilva, mcarvalho
- **admins**: psantos
- **users**: jsilva, mcarvalho, psantos

## Como Usar

### Passo 1: Subir os Containers

```bash
docker-compose up -d
```

Aguarde alguns segundos para os containers iniciarem completamente.

### Passo 2: Verificar se os Containers Estão Rodando

```bash
docker-compose ps
```

Você deve ver os containers `openldap`, `ldap-proxy` e `phpldapadmin` rodando.

### Passo 3: Verificar os Logs (Opcional)

```bash
# Ver logs do OpenLDAP
docker-compose logs openldap

# Ver logs do Proxy LDAP
docker-compose logs ldap-proxy
```

### Passo 4: Acessar o phpLDAPadmin (Opcional)

1. Abra o navegador em http://localhost:8080
2. Clique em "login"
3. Login DN: `cn=admin,dc=example,dc=com`
4. Password: `admin123`

Você poderá visualizar toda a estrutura LDAP através da interface web.

### Passo 5: Executar a Aplicação .NET

```bash
cd LdapPocApp
dotnet run
```

A aplicação irá:
1. Conectar diretamente ao OpenLDAP
2. Listar todos os usuários
3. Listar todos os grupos
4. Conectar via Proxy LDAP
5. Autenticar um usuário específico

## Exemplo de Saída Esperada

```
=== POC LDAP com .NET 9 ===

--- Teste 1: Conexão Direta com OpenLDAP ---
Conectando a OpenLDAP Direto (localhost:389)...
Autenticando como cn=admin,dc=example,dc=com...
Conexão e autenticação bem-sucedidas!

Buscando usuários em ou=users,dc=example,dc=com...

  Usuário 1:
    DN: uid=jsilva,ou=users,dc=example,dc=com
    UID: jsilva
    Nome Completo: João Silva
    Nome: João
    Sobrenome: Silva
    Email: joao.silva@example.com

  Usuário 2:
    DN: uid=mcarvalho,ou=users,dc=example,dc=com
    UID: mcarvalho
    Nome Completo: Maria Carvalho
    Nome: Maria
    Sobrenome: Carvalho
    Email: maria.carvalho@example.com

Total de usuários encontrados: 3

Buscando grupos em ou=groups,dc=example,dc=com...

  Grupo 1:
    DN: cn=developers,ou=groups,dc=example,dc=com
    Nome: developers
    Descrição: Grupo de Desenvolvedores
    Membros:
      - uid=jsilva,ou=users,dc=example,dc=com
      - uid=mcarvalho,ou=users,dc=example,dc=com

...
```

## Testando com ldapsearch (Linha de Comando)

Se você tiver o ldap-utils instalado, pode testar também via linha de comando:

```bash
# Listar todos os usuários
ldapsearch -x -H ldap://localhost:389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "ou=users,dc=example,dc=com"

# Listar todos os grupos
ldapsearch -x -H ldap://localhost:389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "ou=groups,dc=example,dc=com"

# Testar conexão via Proxy
ldapsearch -x -H ldap://localhost:1389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "ou=users,dc=example,dc=com"
```

## Parar os Containers

```bash
docker-compose down
```

Para remover também os volumes (dados persistidos):

```bash
docker-compose down -v
```

## Troubleshooting

### Container não inicia
```bash
docker-compose logs [nome-do-container]
```

### Porta já em uso
Verifique se as portas 389, 1389 ou 8080 já estão em uso:
```bash
# Windows
netstat -ano | findstr "389"
netstat -ano | findstr "1389"
netstat -ano | findstr "8080"

# Linux/Mac
lsof -i :389
lsof -i :1389
lsof -i :8080
```

### Erro de conexão na aplicação .NET
Certifique-se de que os containers estão rodando:
```bash
docker-compose ps
```

### Usuários não aparecem
Os arquivos LDIF podem demorar alguns segundos para serem processados. Aguarde 10-15 segundos após o `docker-compose up` e tente novamente.

## Customizações

### Adicionar Novos Usuários

Edite o arquivo `ldap-custom/ldif/02-users.ldif` e reinicie os containers:

```bash
docker-compose down -v
docker-compose up -d
```

### Modificar Configurações do LDAP

Edite o arquivo `docker-compose.yml` nas seções `environment` dos serviços.

## Tecnologias Utilizadas

- Docker & Docker Compose
- OpenLDAP (osixia/openldap:1.5.0)
- phpLDAPadmin
- .NET 9
- Novell.Directory.Ldap.NETStandard 4.0.0

## Referências

- [OpenLDAP Documentation](https://www.openldap.org/doc/)
- [Novell LDAP Library](https://github.com/dsbenghe/Novell.Directory.Ldap.NETStandard)
- [LDIF Format](https://en.wikipedia.org/wiki/LDAP_Data_Interchange_Format)
