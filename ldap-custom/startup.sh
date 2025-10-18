#!/bin/bash -e
#
# https://github.com/osixia/docker-light-baseimage/blob/stable/image/tool/log-helper
#

# Reduce maximum number of number of open file descriptors to 1024
# otherwise slapd consumes two orders of magnitude more of RAM
# see https://github.com/docker/docker/issues/8231
ulimit -n 1024

# Add a container state file to check if the container is started for the first time
FIRST_START_DONE="${CONTAINER_STATE_DIR}/slapd-first-start-done"

# container first start
if [ ! -e "${FIRST_START_DONE}" ]; then

  # adapt ldap config
  /container/tool/template-to-file "${CONTAINER_SERVICE_DIR}/slapd/assets/config/ldap.conf" "/etc/ldap/ldap.conf"

  # if there is no database, create a new one
  if [ ! -d "/var/lib/ldap/cn=config" ] && [ -z "$(ls -A /var/lib/ldap)" ] && [ ! -d "/etc/ldap/slapd.d/cn=config" ] && [ -z "$(ls -A /etc/ldap/slapd.d)" ]; then
    log-helper info "Database and config directory are empty..."
    log-helper info "Init new ldap server..."

    # create directory
    mkdir -p /var/lib/ldap
    mkdir -p /etc/ldap/slapd.d

    # generate password
    if [ -z "${LDAP_ADMIN_PASSWORD}" ]; then
      LDAP_ADMIN_PASSWORD=$(pwgen -c -n -1 12)
      log-helper info "Missing LDAP_ADMIN_PASSWORD, generated value: ${LDAP_ADMIN_PASSWORD}"
    fi

    if [ -z "${LDAP_CONFIG_PASSWORD}" ]; then
      LDAP_CONFIG_PASSWORD=$(pwgen -c -n -1 12)
      log-helper info "Missing LDAP_CONFIG_PASSWORD, generated value: ${LDAP_CONFIG_PASSWORD}"
    fi

    # create slapd.ldif
    /container/tool/template-to-file "${CONTAINER_SERVICE_DIR}/slapd/assets/config/slapd.ldif" "/etc/ldap/slapd.ldif"

    # create database
    slapadd -F /etc/ldap/slapd.d -n 0 -l /etc/ldap/slapd.ldif

    # start slapd
    /usr/sbin/slapd -h "ldap:/// ldapi:///" -F /etc/ldap/slapd.d

    # wait for slapd
    ldap-wait

    # add bootstrap schemas
    for schema in ${CONTAINER_SERVICE_DIR}/slapd/assets/config/bootstrap/schema/ldap/*.schema; do
      log-helper info "Add bootstrap schema ${schema}..."
      ldapadd -H ldapi:/// -Y EXTERNAL -f "${schema}"
    done

    # add bootstrap ldif
    for ldif in ${CONTAINER_SERVICE_DIR}/slapd/assets/config/bootstrap/ldif/*.ldif; do
      /container/tool/template-to-file "${ldif}" "${ldif}.tmp"
      log-helper info "Add bootstrap ldif ${ldif}..."
      ldapadd -H ldapi:/// -Y EXTERNAL -f "${ldif}.tmp"
      rm "${ldif}.tmp"
    done

    # add custom bootstrap ldif
    for ldif in ${CONTAINER_SERVICE_DIR}/slapd/assets/config/bootstrap/ldif/custom/*.ldif; do
      if [ -f "${ldif}" ]; then
        /container/tool/template-to-file "${ldif}" "${ldif}.tmp"
        log-helper info "Add custom bootstrap ldif ${ldif}..."
        ldapadd -H ldapi:/// -Y EXTERNAL -f "${ldif}.tmp"
        rm "${ldif}.tmp"
      fi
    done

    # stop slapd
    kill $(cat /var/run/slapd.pid)
    sleep 1
  fi

  # add tls config if specified
  if [[ ${LDAP_TLS} == "true" ]]; then
    log-helper info "Add TLS config..."
    /container/tool/add-tls-config
  fi

  # add replication config if specified
  if [[ ${LDAP_REPLICATION} == "true" ]]; then
    log-helper info "Add replication config..."
    /container/tool/add-replication-config
  fi

  # remove config files
  log-helper info "Remove config files..."
  # rm -rf ${CONTAINER_SERVICE_DIR}/slapd/assets/config/bootstrap/ldif/*
  rm -f /etc/ldap/slapd.ldif

  touch "${FIRST_START_DONE}"
fi

# fix permissions
chown -R openldap:openldap /var/lib/ldap
chown -R openldap:openldap /etc/ldap/slapd.d

log-helper info "Starting slapd..."
/usr/sbin/slapd -h "ldap:/// ldapi:/// ldaps:///" -F /etc/ldap/slapd.d -d "${LDAP_LOG_LEVEL}"
