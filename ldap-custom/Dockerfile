FROM osixia/openldap:1.5.0

# OpenLDAP customizado com dados iniciais
#
# Este Dockerfile estende a imagem oficial osixia/openldap adicionando
# dados iniciais através de arquivos LDIF que são carregados automaticamente
# durante a primeira inicialização do container.
#
# Os arquivos LDIF em ./ldif/ definem:
# - 01-base-structure.ldif: Estrutura de OUs (users, groups)
# - 02-users.ldif: Usuários de teste
# - 03-groups.ldif: Grupos e memberships

# Copiar arquivos LDIF para o diretório de bootstrap customizado
# Estes arquivos serão processados automaticamente na primeira inicialização
COPY ldif /container/service/slapd/assets/config/bootstrap/ldif/custom
