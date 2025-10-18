# POC LDAP - Guia de Setup Replicável

Este guia permite recriar toda a POC do zero de forma automática.

## Pré-requisitos

- Docker Desktop instalado e rodando
- .NET 10 SDK (RC ou superior)
- PowerShell (Windows) ou Bash (Linux/Mac)

## Estrutura do Projeto

```
poc-ldap/
├── docker-compose.yml          # Orquestração dos containers
├── ldap-custom/                # Configurações do OpenLDAP
│   ├── Dockerfile
│   ├── startup.sh             # Script de inicialização e carga de dados
│   └── ldif/                  # Arquivos LDIF
│       ├── 01-base-structure.ldif
│       ├── 02-users.ldif
│       └── 03-groups.ldif
├── proxy/                      # Configurações do ProxyLDAP
│   ├── Dockerfile
│   └── ldif/
│       └── 01-proxy-combined.ldif
└── LdapPocApp/                 # Aplicação console .NET
    ├── LdapPocApp.csproj      # Projeto .NET
    └── Program.cs             # Código da aplicação
```

## Setup do Zero (Método Automático)

### 1. Iniciar containers

```bash
docker-compose up -d
```

### 2. Aguardar inicialização

Os containers são configurados automaticamente na inicialização:
- OpenLDAP carrega os dados dos arquivos LDIF em `ldap-custom/ldif/`
- Proxy LDAP configura o backend automaticamente via `proxy/ldif/`

Aguarde cerca de 10-20 segundos para os containers inicializarem completamente.

### 3. Testar aplicação

```bash
cd LdapPocApp
dotnet run
```

## Setup do Zero (Método Manual)

Se os scripts automáticos falharem, siga estes passos:

### 1. Subir containers

```bash
docker-compose up -d
sleep 20  # Aguarda inicialização
```

### 2. Carregar dados no OpenLDAP

```bash
docker exec openldap ldapadd -x -D "cn=admin,dc=example,dc=com" -w admin123 <<EOF
dn: ou=users,dc=example,dc=com
objectClass: organizationalUnit
ou: users

dn: ou=groups,dc=example,dc=com
objectClass: organizationalUnit
ou: groups
EOF

# Carregar usuários
docker exec openldap ldapadd -x -D "cn=admin,dc=example,dc=com" -w admin123 <<EOF
dn: uid=jsilva,ou=users,dc=example,dc=com
objectClass: inetOrgPerson
objectClass: posixAccount
objectClass: shadowAccount
uid: jsilva
cn: João Silva
sn: Silva
givenName: João
mail: joao.silva@example.com
userPassword: senha123
uidNumber: 10001
gidNumber: 10001
homeDirectory: /home/jsilva
loginShell: /bin/bash
EOF

# (Repetir para outros usuários e grupos conforme ldap-custom/ldif/)
```

### 3. Configurar Proxy LDAP

```bash
# Carregar módulo
docker exec ldap-proxy ldapmodify -Y EXTERNAL -H ldapi:/// <<EOF
dn: cn=module{0},cn=config
changetype: modify
add: olcModuleLoad
olcModuleLoad: back_ldap
EOF

# Ajustar suffix MDB
docker exec ldap-proxy ldapmodify -Y EXTERNAL -H ldapi:/// <<EOF
dn: olcDatabase={1}mdb,cn=config
changetype: modify
replace: olcSuffix
olcSuffix: dc=unused,dc=local
EOF

# Adicionar backend LDAP
docker exec ldap-proxy ldapadd -Y EXTERNAL -H ldapi:/// <<EOF
dn: olcDatabase={2}ldap,cn=config
objectClass: olcDatabaseConfig
objectClass: olcLDAPConfig
olcDatabase: {2}ldap
olcSuffix: dc=example,dc=com
olcDbURI: ldap://openldap:389
olcDbIDAssertBind: mode=none flags=non-prescriptive bindmethod=simple binddn="cn=admin,dc=example,dc=com" credentials="admin123"
EOF
```

## Resetar Tudo

Para começar completamente do zero:

```bash
# Parar e remover tudo (incluindo volumes)
docker-compose down -v

# Subir novamente
docker-compose up -d

# Os containers serão reconfigurados automaticamente
```

## Credenciais

### Admin OpenLDAP
- **DN:** `cn=admin,dc=example,dc=com`
- **Senha:** `admin123`

### Usuários de Teste
1. **João Silva**
   - DN: `uid=jsilva,ou=users,dc=example,dc=com`
   - Senha: `senha123`

2. **Maria Carvalho**
   - DN: `uid=mcarvalho,ou=users,dc=example,dc=com`
   - Senha: `senha456`

3. **Pedro Santos**
   - DN: `uid=psantos,ou=users,dc=example,dc=com`
   - Senha: `senha789`

## Serviços Disponíveis

- **OpenLDAP:** `localhost:389`
- **Proxy LDAP:** `localhost:1389`
- **phpLDAPadmin:** `http://localhost:8080`

## Status Atual

✅ **Funcionando:**
- OpenLDAP direto (porta 389)
- Autenticação de usuários
- Busca de usuários e grupos
- Aplicação .NET

⚠️ **Parcialmente Funcional:**
- Proxy LDAP (autenticação OK, buscas precisam ajustes)

## Solução de Problemas

### Containers não sobem
```bash
docker-compose logs openldap
docker-compose logs ldap-proxy
```

### Dados não carregam
```bash
# Verificar se base existe
docker exec openldap ldapsearch -x -H ldap://localhost:389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "dc=example,dc=com" -s base

# Verificar estrutura OU
docker exec openldap ldapsearch -x -H ldap://localhost:389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "dc=example,dc=com" -s one
```

### Proxy não funciona
```bash
# Verificar configuração
docker exec ldap-proxy ldapsearch -Y EXTERNAL -H ldapi:/// -b "cn=config" "(olcDatabase=*)" dn

# Testar backend direto
docker exec ldap-proxy ldapsearch -x -H ldap://openldap:389 -D "cn=admin,dc=example,dc=com" -w admin123 -b "ou=users,dc=example,dc=com"
```

## Compilar Projeto .NET

```bash
cd LdapPocApp
dotnet build
dotnet run
```

Resultado esperado: 3 usuários e 3 grupos listados.
