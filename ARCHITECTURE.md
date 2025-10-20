# Arquitetura da POC OpenLDAP + ProxyLDAP

## Visão Geral

Esta POC demonstra a implementação de um **servidor LDAP proxy** que redireciona todas as requisições para um servidor LDAP principal, sem armazenar dados localmente.

## Diagrama de Arquitetura

```
┌─────────────────────────────────────────────────────────────────┐
│                        AMBIENTE DOCKER                          │
│                                                                 │
│  ┌──────────────┐                                              │
│  │  Aplicação   │                                              │
│  │  .NET 10     │                                              │
│  │ (LdapPocApp) │                                              │
│  └──────┬───────┘                                              │
│         │                                                       │
│         │ Testa ambos:                                         │
│         │ ① localhost:389 (direto)                             │
│         │ ② localhost:1389 (via proxy)                         │
│         │                                                       │
├─────────┼───────────────────────────────────────────────────────┤
│         │                                                       │
│         ▼                                                       │
│  ┌─────────────────────────────────────────────┐               │
│  │           Rede: ldap-network                │               │
│  │                                              │               │
│  │  ┌────────────────────────────────────┐     │               │
│  │  │       OpenLDAP (porta 389)         │     │               │
│  │  │  ┌──────────────────────────────┐  │     │               │
│  │  │  │  Base de Dados (MDB)         │  │     │               │
│  │  │  │  dc=example,dc=com           │  │     │               │
│  │  │  │                               │  │     │               │
│  │  │  │  ou=users                    │  │     │               │
│  │  │  │  ├─ uid=jsilva               │  │     │               │
│  │  │  │  ├─ uid=mcarvalho            │  │     │               │
│  │  │  │  └─ uid=psantos              │  │     │               │
│  │  │  │                               │  │     │               │
│  │  │  │  ou=groups                   │  │     │               │
│  │  │  │  ├─ cn=developers            │  │     │               │
│  │  │  │  ├─ cn=admins                │  │     │               │
│  │  │  │  └─ cn=users                 │  │     │               │
│  │  │  └──────────────────────────────┘  │     │               │
│  │  └────────────┬───────────────────────┘     │               │
│  │               │                              │               │
│  │               ▲                              │               │
│  │               │                              │               │
│  │               │ Requisições LDAP             │               │
│  │               │ redirecionadas               │               │
│  │               │                              │               │
│  │  ┌────────────┴───────────────────────┐     │               │
│  │  │    ProxyLDAP (porta 1389)          │     │               │
│  │  │  ┌──────────────────────────────┐  │     │               │
│  │  │  │  Configuração (cn=config)    │  │     │               │
│  │  │  │                               │  │     │               │
│  │  │  │  • Módulo: back_ldap         │  │     │               │
│  │  │  │  • Backend: ldap://          │  │     │               │
│  │  │  │    openldap:389              │  │     │               │
│  │  │  │  • Modo: olcDbRebindAsUser   │  │     │               │
│  │  │  │  • Sem DB local (MDB         │  │     │               │
│  │  │  │    desabilitado)             │  │     │               │
│  │  │  └──────────────────────────────┘  │     │               │
│  │  └──────────────────────────────────┘  │     │               │
│  │                                         │     │               │
│  │  ┌────────────────────────────────────┐│     │               │
│  │  │   phpLDAPadmin (porta 8080)        ││     │               │
│  │  │   Interface Web GUI                ││     │               │
│  │  │   Conecta a: openldap:389          ││     │               │
│  │  └────────────────────────────────────┘│     │               │
│  └─────────────────────────────────────────┘     │               │
└─────────────────────────────────────────────────────────────────┘
```

## Componentes

### 1. OpenLDAP (Servidor Principal)

**Porta:** 389
**Função:** Servidor LDAP real com base de dados

- **Base de Dados:** MDB (Memory-Mapped Database)
- **Domínio:** dc=example,dc=com
- **Armazenamento:** Persistente via Docker volumes
- **Dados:**
  - 3 usuários (jsilva, mcarvalho, psantos)
  - 3 grupos (developers, admins, users)

**Inicialização:**
1. Container sobe com imagem osixia/openldap:1.5.0
2. Startup script cria base de dados inicial
3. Arquivos LDIF em `ldap-custom/ldif/` são carregados automaticamente:
   - `01-base-structure.ldif`: Cria OUs (users, groups)
   - `02-users.ldif`: Adiciona usuários
   - `03-groups.ldif`: Adiciona grupos e memberships

### 2. ProxyLDAP (Servidor Proxy)

**Porta:** 1389
**Função:** Proxy transparente que redireciona para OpenLDAP

- **Base de Dados Local:** **NENHUMA** (MDB desabilitado)
- **Backend:** back_ldap module
- **Armazenamento:** Apenas configuração (sem dados)

**Configuração Técnica:**

O arquivo `proxy/ldif/01-proxy-combined.ldif` configura o proxy:

```ldif
# 1. Carrega módulo back_ldap
dn: cn=module{0},cn=config
changetype: modify
add: olcModuleLoad
olcModuleLoad: back_ldap

# 2. Desabilita database MDB local (não usado)
dn: olcDatabase={1}mdb,cn=config
changetype: modify
replace: olcSuffix
olcSuffix: dc=disabled,dc=local

# 3. Configura backend LDAP apontando para OpenLDAP
dn: olcDatabase={2}ldap,cn=config
changetype: add
objectClass: olcDatabaseConfig
objectClass: olcLDAPConfig
olcDatabase: {2}ldap
olcSuffix: dc=example,dc=com
olcDbURI: ldap://openldap:389
olcDbRebindAsUser: TRUE          # Repassa credenciais do cliente
olcDbChaseReferrals: TRUE
olcDbIDAssertBind: mode=none flags=non-prescriptive
```

**Características:**
- **Transparente:** Cliente não percebe que está falando com proxy
- **Stateless:** Não mantém estado ou cache
- **Pass-through authentication:** Credenciais do cliente são repassadas ao backend
- **Sem transformação:** Queries e respostas não são modificadas

### 3. phpLDAPadmin (Interface Web)

**Porta:** 8080
**Função:** Interface gráfica para gerenciamento LDAP

- Conecta diretamente ao OpenLDAP (porta 389)
- Permite visualizar estrutura, usuários e grupos
- Útil para debug e validação de dados

### 4. Aplicação .NET 10

**Função:** Cliente de teste que valida a POC

Testa três cenários:
1. **Conexão direta ao OpenLDAP** (localhost:389)
2. **Conexão via ProxyLDAP** (localhost:1389)
3. **Autenticação de usuário** com credenciais específicas

## Fluxo de Requisição

### Cenário 1: Conexão Direta

```
App .NET → OpenLDAP:389 → Resposta
```

1. App se conecta diretamente ao OpenLDAP
2. Autentica com admin credentials
3. Realiza queries (busca usuários/grupos)
4. Recebe resultados do banco de dados MDB

### Cenário 2: Conexão via Proxy

```
App .NET → ProxyLDAP:1389 → OpenLDAP:389 → Resposta → ProxyLDAP → App .NET
```

1. App se conecta ao ProxyLDAP (porta 1389)
2. ProxyLDAP recebe requisição LDAP
3. ProxyLDAP **repassa** requisição ao OpenLDAP:389
   - Credenciais do cliente são repassadas (olcDbRebindAsUser: TRUE)
   - Query é encaminhada sem modificação
4. OpenLDAP processa query no banco de dados MDB
5. OpenLDAP retorna resultado ao ProxyLDAP
6. ProxyLDAP **repassa** resultado ao cliente
7. App recebe mesmos dados que receberia do OpenLDAP direto

## Por Que Usar Proxy LDAP?

Esta arquitetura é útil em cenários como:

### 1. Isolamento de Rede
- Backend LDAP em rede privada inacessível aos clientes
- Proxy em DMZ aceita conexões externas
- Adiciona camada de segurança

### 2. Load Balancing
- Um proxy pode distribuir carga entre múltiplos backends LDAP
- Permite escalabilidade horizontal

### 3. Agregação de Múltiplos Diretórios
- Proxy pode combinar resultados de vários servidores LDAP
- Apresenta visão unificada aos clientes

### 4. Transformação de Dados
- Proxy pode reescrever DNs
- Pode filtrar ou modificar atributos
- Útil para migração entre schemas diferentes

### 5. Caching
- Proxy pode cachear queries frequentes
- Reduz carga no backend

### 6. Auditoria e Logging
- Todas as requisições passam pelo proxy
- Facilita monitoramento centralizado

## Diferenças Técnicas: OpenLDAP vs ProxyLDAP

| Aspecto | OpenLDAP | ProxyLDAP |
|---------|----------|-----------|
| **Database Backend** | MDB (lmdb) | back_ldap |
| **Armazena Dados?** | Sim | Não |
| **Volume de Dados** | openldap-data (usado) | ldap-proxy-data (não usado) |
| **Porta** | 389 | 1389 |
| **Configuração** | LDAP_DOMAIN, LDAP_ORGANISATION | Mesmas vars, mas ignoradas após setup |
| **LDIF Bootstrap** | Dados (users, groups) | Configuração (backend proxy) |
| **Função** | Servidor LDAP autoritativo | Intermediário/Gateway |

## Detalhes de Implementação

### Volumes Docker

```yaml
volumes:
  openldap-data:          # MDB database files
  openldap-config:        # slapd.d configuration
  ldap-proxy-config:      # Apenas configuração do proxy
  # Nota: ldap-proxy-data NÃO é necessário (proxy não armazena dados)
```

### Variáveis de Ambiente

**OpenLDAP:**
```yaml
LDAP_ORGANISATION: "Example Corp"
LDAP_DOMAIN: "example.com"           # Gera dc=example,dc=com
LDAP_ADMIN_PASSWORD: "admin123"
LDAP_CONFIG_PASSWORD: "config123"
```

**ProxyLDAP:**
```yaml
# Estas variáveis são necessárias apenas para inicialização da imagem base
# Após o LDIF de configuração ser aplicado, o MDB local é desabilitado
LDAP_ORGANISATION: "Proxy Corp"      # Não usado após setup
LDAP_DOMAIN: "proxy.example.com"     # Não usado após setup
LDAP_CONFIG_PASSWORD: "proxyconfig123"
```

### Healthchecks

**OpenLDAP:**
```bash
ldapsearch -x -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "dc=example,dc=com" -s base
```
Testa se o servidor está respondendo e base existe.

**ProxyLDAP:**
```bash
ldapsearch -Y EXTERNAL -H ldapi:/// \
  -b "cn=config" -s base
```
Testa se a configuração está acessível (não testa backend).

## Validação da POC

### Teste Manual

```bash
# 1. Verificar containers
docker-compose ps

# 2. Testar OpenLDAP direto
docker exec openldap ldapsearch -x \
  -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid=jsilva

# 3. Testar via Proxy (de dentro do container ldap-proxy)
docker exec ldap-proxy ldapsearch -x \
  -H ldap://localhost:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid=jsilva

# 4. Testar Proxy do host
ldapsearch -x -H ldap://localhost:1389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "ou=users,dc=example,dc=com" uid=jsilva
```

### Teste Automatizado

Execute a aplicação .NET:
```bash
cd LdapPocApp
dotnet run
```

A aplicação valida:
- ✅ Conexão ao OpenLDAP
- ✅ Conexão ao ProxyLDAP
- ✅ Busca de usuários (ambos retornam os mesmos 3 usuários)
- ✅ Busca de grupos (ambos retornam os mesmos 3 grupos)
- ✅ Autenticação de usuário específico

## Troubleshooting

### Proxy não responde

**Verificar configuração do backend:**
```bash
docker exec ldap-proxy ldapsearch -Y EXTERNAL -H ldapi:/// \
  -b "cn=config" "(olcDatabase=*)" dn olcSuffix olcDbURI
```

Deve mostrar:
```
dn: olcDatabase={2}ldap,cn=config
olcSuffix: dc=example,dc=com
olcDbURI: ldap://openldap:389
```

### Proxy retorna erro "No such object"

**Verificar conectividade com backend:**
```bash
# De dentro do container proxy, testar acesso ao OpenLDAP
docker exec ldap-proxy ldapsearch -x \
  -H ldap://openldap:389 \
  -D "cn=admin,dc=example,dc=com" -w admin123 \
  -b "dc=example,dc=com" -s base
```

Se falhar, problema de rede ou OpenLDAP não está pronto.

### Autenticação falha via proxy

Verificar se `olcDbRebindAsUser: TRUE` está configurado:
```bash
docker exec ldap-proxy ldapsearch -Y EXTERNAL -H ldapi:/// \
  -b "olcDatabase={2}ldap,cn=config" -s base olcDbRebindAsUser
```

## Conclusão

Esta POC demonstra com sucesso:
- ✅ ProxyLDAP **NÃO armazena dados localmente**
- ✅ ProxyLDAP **apenas repassa requisições** ao OpenLDAP
- ✅ Clientes podem se conectar a ambos (direto ou via proxy) e recebem os mesmos resultados
- ✅ Autenticação funciona em ambos os cenários
- ✅ Arquitetura escalável para cenários corporativos reais

O proxy é **transparente** - a aplicação .NET não precisa saber se está falando com o servidor real ou com o proxy.
