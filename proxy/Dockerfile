FROM osixia/openldap:1.5.0

# ProxyLDAP - Servidor LDAP configurado apenas como proxy
#
# Este container NÃO possui base de dados própria. Ele é configurado
# usando o módulo back_ldap do OpenLDAP para funcionar como proxy,
# redirecionando todas as requisições LDAP para o servidor OpenLDAP principal.
#
# O arquivo LDIF de configuração (01-proxy-combined.ldif):
# 1. Carrega o módulo back_ldap
# 2. Desabilita o database MDB local (não usado)
# 3. Configura um backend LDAP apontando para openldap:389
# 4. Habilita olcDbRebindAsUser para repassar credenciais do cliente
#
# Fluxo: Cliente -> ProxyLDAP (porta 1389) -> OpenLDAP (porta 389)

# Copiar arquivos LDIF de configuração do proxy
# Estes arquivos configuram o backend LDAP na primeira inicialização
COPY ldif /container/service/slapd/assets/config/bootstrap/ldif/custom