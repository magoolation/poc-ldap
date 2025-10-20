# POC LDAP - Guia de Setup Replicável

Este guia permite recriar toda a POC do zero de forma automática.

## 🎯 Arquitetura

Esta POC implementa um **ProxyLDAP que NÃO armazena dados**. O proxy apenas **repassa requisições** para o OpenLDAP principal.

**📖 Para detalhes técnicos:** Consulte [ARCHITECTURE.md](ARCHITECTURE.md)

## Pré-requisitos

- Docker Desktop instalado e rodando
- .NET 10 SDK
- PowerShell (Windows) ou Bash (Linux/Mac)
- Opcional: ldap-utils para testes via linha de comando

## Estrutura do Projeto

```
poc-ldap/
├── docker-compose.yml          # Orquestração dos containers
├── ARCHITECTURE.md             # Documentação técnica detalhada
├── ldap-custom/                # Configurações do OpenLDAP
│   ├── Dockerfile
│   ├── startup.sh              # Script de inicialização
│   └── ldif/                   # Arquivos LDIF com dados
│       ├── 01-base-structure.ldif
│       ├── 02-users.ldif
│       └── 03-groups.ldif
├── proxy/                      # Configurações do ProxyLDAP
│   ├── Dockerfile
│   └── ldif/
│       └── 01-proxy-combined.ldif  # Config do backend proxy
└── LdapPocApp/                 # Aplicação console .NET 10
    ├── LdapPocApp.csproj
    └── Program.cs
```

## 🚀 Setup do Zero (Método Automático)

### 1. Iniciar containers

```bash
docker-compose up -d
```

### 2. Aguardar inicialização

Os containers são configurados **automaticamente** na inicialização:

- **OpenLDAP**: Carrega dados dos arquivos LDIF em `ldap-custom/ldif/`
  - 3 usuários (jsilva, mcarvalho, psantos)
  - 3 grupos (developers, admins, users)

- **ProxyLDAP**: Configura backend automaticamente via `proxy/ldif/01-proxy-combined.ldif`
  - Carrega módulo back_ldap
  - Desabilita MDB local (não armazena dados)
  - Aponta para `ldap://openldap:389`

**Aguarde 10-20 segundos** para os containers inicializarem completamente.

### 3. Verificar status

```bash
docker-compose ps
```

Todos os containers devem estar **healthy** (openldap, ldap-proxy, phpldapadmin).

### 4. Testar aplicação

```bash
cd LdapPocApp
dotnet run
```

**Resultado esperado:**
- 3 usuários listados via OpenLDAP direto (porta 389)
- 3 usuários listados via ProxyLDAP (porta 1389) - **mesmos resultados!**
- 3 grupos listados em ambos
- Autenticação de usuário bem-sucedida

## 🔧 Setup Manual (Fallback)

**Use apenas se o método automático falhar.**

### 1. Subir containers

```bash
docker-compose up -d
sleep 20  # Aguarda inicialização
```

### 2. Verificar se dados foram carregados no OpenLDAP

```bash
# Listar usuários
docker exec openldap ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid
```

Se retornar vazio, carregue manualmente:

```bash
# Criar OUs
docker exec openldap ldapadd -x -D "cn=admin,dc=example,dc=com" -w admin123 <<EOF
dn: ou=users,dc=example,dc=com
objectClass: organizationalUnit
ou: users

dn: ou=groups,dc=example,dc=com
objectClass: organizationalUnit
ou: groups
EOF

# Carregar usuários (exemplo)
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

### 3. Verificar configuração do Proxy

```bash
# Verificar backend LDAP
docker exec ldap-proxy ldapsearch -Y EXTERNAL -H ldapi:/// \
  -b "cn=config" "(olcDatabase={2}ldap)" dn olcSuffix olcDbURI
```

**Deve retornar:**
```
dn: olcDatabase={2}ldap,cn=config
olcSuffix: dc=example,dc=com
olcDbURI: ldap://openldap:389
```

Se não retornar, aplique manualmente o LDIF de configuração:

```bash
docker exec ldap-proxy ldapadd -Y EXTERNAL -H ldapi:/// -f \
  /container/service/slapd/assets/config/bootstrap/ldif/custom/01-proxy-combined.ldif
```

## ♻️ Resetar Tudo

Para começar completamente do zero:

```bash
# Parar e remover tudo (incluindo volumes)
docker-compose down -v

# Subir novamente
docker-compose up -d
```

Os containers serão reconfigurados automaticamente.

## 🔑 Credenciais

### Admin OpenLDAP
- **DN:** `cn=admin,dc=example,dc=com`
- **Senha:** `admin123`

### Usuários de Teste

| Nome | DN | Senha |
|------|-----|-------|
| João Silva | `uid=jsilva,ou=users,dc=example,dc=com` | `senha123` |
| Maria Carvalho | `uid=mcarvalho,ou=users,dc=example,dc=com` | `senha456` |
| Pedro Santos | `uid=psantos,ou=users,dc=example,dc=com` | `senha789` |

## 🌐 Serviços Disponíveis

| Serviço | Endereço | Descrição |
|---------|----------|-----------|
| **OpenLDAP** | `localhost:389` | Servidor LDAP com base de dados |
| **ProxyLDAP** | `localhost:1389` | Proxy transparente (sem dados) |
| **phpLDAPadmin** | `http://localhost:8080` | Interface web de gerenciamento |

## ✅ Status de Funcionamento

**Totalmente Funcional:**
- ✅ OpenLDAP direto (porta 389)
- ✅ ProxyLDAP (porta 1389) - repassa todas as queries
- ✅ Autenticação de usuários (ambos os caminhos)
- ✅ Busca de usuários e grupos (ambos os caminhos)
- ✅ Aplicação .NET 10
- ✅ phpLDAPadmin

**O ProxyLDAP retorna exatamente os mesmos resultados que o OpenLDAP direto!**

## 🧪 Testes de Validação

### Teste 1: OpenLDAP Direto

```bash
# Listar usuários
ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid cn mail

# Listar grupos
ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=groups,dc=example,dc=com" cn member
```

### Teste 2: Via ProxyLDAP (deve retornar os mesmos resultados!)

```bash
# Listar usuários via proxy
ldapsearch -x -H ldap://localhost:1389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid cn mail

# Listar grupos via proxy
ldapsearch -x -H ldap://localhost:1389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=groups,dc=example,dc=com" cn member
```

### Teste 3: Autenticação de Usuário

```bash
# Via OpenLDAP direto
ldapwhoami -x -H ldap://localhost:389 \
  -D "uid=jsilva,ou=users,dc=example,dc=com" -w senha123

# Via Proxy
ldapwhoami -x -H ldap://localhost:1389 \
  -D "uid=jsilva,ou=users,dc=example,dc=com" -w senha123
```

Ambos devem retornar: `dn:uid=jsilva,ou=users,dc=example,dc=com`

## 🔍 Solução de Problemas

### Containers não sobem

```bash
docker-compose logs openldap
docker-compose logs ldap-proxy
```

Verifique se as portas 389, 1389 ou 8080 já estão em uso.

### Dados não carregam no OpenLDAP

```bash
# Verificar se base existe
docker exec openldap ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "dc=example,dc=com" -s base

# Verificar OUs
docker exec openldap ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "dc=example,dc=com" -s one
```

**Solução:** Se vazio, use o método manual de setup (seção acima).

### Proxy não redireciona queries

```bash
# Verificar configuração do backend
docker exec ldap-proxy ldapsearch -Y EXTERNAL -H ldapi:/// \
  -b "cn=config" "(olcDatabase=*)" dn olcSuffix olcDbURI
```

**Deve mostrar:**
- `olcDatabase={2}ldap,cn=config`
- `olcSuffix: dc=example,dc=com`
- `olcDbURI: ldap://openldap:389`

**Testar conectividade do proxy ao OpenLDAP:**

```bash
docker exec ldap-proxy ldapsearch -x -H ldap://openldap:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid
```

Se falhar, problema de rede ou OpenLDAP não está pronto.

### Aplicação .NET não compila/executa

```bash
cd LdapPocApp
dotnet build --verbosity normal
```

Certifique-se de ter o .NET 10 SDK instalado:

```bash
dotnet --version
```

### Healthcheck falhando

```bash
# Verificar saúde dos containers
docker inspect openldap | grep -A 10 Health
docker inspect ldap-proxy | grep -A 10 Health
```

Aguarde até 30 segundos após `docker-compose up` para containers ficarem healthy.

## 📚 Próximos Passos

1. **Entender a Arquitetura:** Leia [ARCHITECTURE.md](ARCHITECTURE.md)
2. **Testar a Aplicação:** Execute `dotnet run` em `LdapPocApp/`
3. **Explorar phpLDAPadmin:** Acesse http://localhost:8080
4. **Validar o Proxy:** Compare resultados das portas 389 e 1389
5. **Customizar:** Adicione novos usuários/grupos editando os arquivos LDIF

## 🎓 O Que Você Vai Aprender

- ✅ Como configurar OpenLDAP em Docker
- ✅ Como implementar um proxy LDAP transparente
- ✅ Diferença entre proxy e servidor LDAP com dados
- ✅ Como usar módulo back_ldap do OpenLDAP
- ✅ Integração LDAP com .NET 10
- ✅ Estrutura LDIF e organização de diretórios

## 📖 Documentação Adicional

- [README.md](README.md) - Visão geral e guia de uso
- [ARCHITECTURE.md](ARCHITECTURE.md) - Arquitetura técnica detalhada
- [OpenLDAP Documentation](https://www.openldap.org/doc/)
- [back-ldap Manual](https://www.openldap.org/software/man.cgi?query=slapd-ldap)
