#!/usr/bin/env bash
# =============================================================================
# Jednorazové pripojenie GitHub repozitára k Azure pre Zrnko (idempotentné).
#
# Čo urobí:
#   1. zaregistruje potrebné resource providery v subscription,
#   2. vytvorí resource groups rg-zrnko-test a rg-zrnko-prod,
#   3. vytvorí identitu pre GitHub Actions (OIDC, bez hesiel) pre každé prostredie:
#        --mode identity (default) user-assigned managed identity id-zrnko-github-<env>
#                                  + federated credentials — stačia práva na úrovni RG,
#        --mode app                Entra app registration + service principal
#                                  (fallback; vyžaduje právo vytvárať app registrations),
#   4. priradí role na resource groups (Contributor + obmedzený RBAC Administrator,
#      lebo Bicep priraďuje roly managed identite aplikácií),
#   5. vytvorí GitHub environments `test` a `production` a nastaví secrets cez `gh`,
#   6. s --expires-on dá resource groups tag expiresOn a pripraví environment `teardown`
#      pre workflow teardown.yml, ktorý ich v ten deň zmaže (aj s identitami pre Actions).
#
# Použitie:
#   scripts/bootstrap-azure.sh --subscription <id> --repo <owner/repo> \
#       [--location westeurope] [--mode identity|app] [--approver-self] \
#       [--expires-on YYYY-MM-DD]
#
# Predpoklady: az (prihlásený: `az login`), gh (prihlásený: `gh auth login`), jq.
# Potrebné práva: Owner (alebo Contributor + User Access Administrator) na subscription,
# resp. na oboch resource groups, ak už existujú. Pre --mode app navyše právo vytvárať
# app registrations v Entra ID (ak ho nemáš, musí skript spustiť admin tenantu).
# =============================================================================
set -euo pipefail

SUBSCRIPTION_ID=""
REPO=""
LOCATION="westeurope"
MODE="identity"
APPROVER_SELF=false
ENVIRONMENTS=(test prod)
EXPIRES_ON=""

usage() {
  sed -n '2,26p' "$0"
  exit "${1:-0}"
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --subscription) SUBSCRIPTION_ID="$2"; shift 2 ;;
    --repo) REPO="$2"; shift 2 ;;
    --location) LOCATION="$2"; shift 2 ;;
    --mode) MODE="$2"; shift 2 ;;
    --approver-self) APPROVER_SELF=true; shift ;;
    --expires-on) EXPIRES_ON="$2"; shift 2 ;;
    -h | --help) usage 0 ;;
    *) echo "Neznámy parameter: $1" >&2; usage 1 ;;
  esac
done

[[ -n "$SUBSCRIPTION_ID" && -n "$REPO" ]] || usage 1
[[ "$MODE" == "identity" || "$MODE" == "app" ]] || { echo "--mode musí byť identity alebo app" >&2; exit 1; }
[[ "$REPO" =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ ]] || { echo "--repo musí byť v tvare owner/repo" >&2; exit 1; }
if [[ -n "$EXPIRES_ON" ]]; then
  # V režime app identity žijú v Entra ID, nie v RG - zmazanie RG by pipeline nezamklo.
  [[ "$MODE" == "identity" ]] || { echo "--expires-on funguje len s --mode identity" >&2; exit 1; }
  parsed="$(date -j -f %Y-%m-%d "$EXPIRES_ON" +%F 2>/dev/null || date -d "$EXPIRES_ON" +%F 2>/dev/null || true)"
  [[ "$parsed" == "$EXPIRES_ON" ]] || { echo "--expires-on musí byť platný dátum YYYY-MM-DD" >&2; exit 1; }
  [[ ! "$EXPIRES_ON" < "$(TZ=Europe/Bratislava date +%F)" ]] || { echo "--expires-on nesmie byť v minulosti" >&2; exit 1; }
fi

step() { printf '\n\033[1;36m━━ %s\033[0m\n' "$*"; }
ok() { printf '  \033[32m✔\033[0m %s\n' "$*"; }
info() { printf '  · %s\n' "$*"; }

for tool in az gh jq; do
  command -v "$tool" >/dev/null || { echo "Chýba nástroj: $tool" >&2; exit 1; }
done
az account show >/dev/null 2>&1 || { echo "Najprv sa prihlás: az login" >&2; exit 1; }
gh auth status >/dev/null 2>&1 || { echo "Najprv sa prihlás: gh auth login" >&2; exit 1; }

# GitHub environment pre dané Azure prostredie.
gh_env() { [[ "$1" == "prod" ]] && echo "production" || echo "test"; }

# Role definition IDs (built-in).
ROLE_CONTRIBUTOR="b24988ac-6180-42a0-ab88-20f7382dd24c"
ROLE_RBAC_ADMIN="f58310d9-a9f6-439a-9e8d-f62e7b41a168"   # Role Based Access Control Administrator
ROLE_READER="acdd72a7-3385-48ef-bd42-f606fba81ae7"
ROLE_ACR_PULL="7f951dda-4ed3-4680-a7ca-43fe172d538d"
ROLE_SB_DATA_OWNER="090c5cfd-751d-490a-894a-3ce6f1109419"
ROLE_BLOB_CONTRIBUTOR="ba92f5b4-2d11-453d-a403-e96b0029c9fe"

# Deployer smie priraďovať (a mazať) len tieto tri roly — presne tie, ktoré priraďuje Bicep.
ALLOWED_ROLES="$ROLE_ACR_PULL, $ROLE_SB_DATA_OWNER, $ROLE_BLOB_CONTRIBUTOR"
RBAC_CONDITION="((!(ActionMatches{'Microsoft.Authorization/roleAssignments/write'})) OR (@Request[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ALLOWED_ROLES})) AND ((!(ActionMatches{'Microsoft.Authorization/roleAssignments/delete'})) OR (@Resource[Microsoft.Authorization/roleAssignments:RoleDefinitionId] ForAnyOfAnyValues:GuidEquals {$ALLOWED_ROLES}))"

# assign_role <principalObjectId> <roleId> <scope> [condition]
assign_role() {
  local principal="$1" role="$2" scope="$3" condition="${4:-}"
  local existing
  existing="$(az role assignment list --assignee "$principal" --role "$role" --scope "$scope" --query "[0].id" -o tsv 2>/dev/null || true)"
  if [[ -n "$existing" ]]; then
    ok "rola $(az role definition list --name "$role" --query '[0].roleName' -o tsv) už existuje na ${scope##*/}"
    return
  fi
  local args=(--assignee-object-id "$principal" --assignee-principal-type ServicePrincipal --role "$role" --scope "$scope" -o none)
  [[ -n "$condition" ]] && args+=(--condition "$condition" --condition-version 2.0)
  # Nový principal sa v Entra replikuje pár sekúnd — skúsime niekoľkokrát.
  for attempt in 1 2 3 4 5 6; do
    if az role assignment create "${args[@]}" 2>/dev/null; then
      ok "rola $(az role definition list --name "$role" --query '[0].roleName' -o tsv) na ${scope##*/}"
      return
    fi
    info "čakám na replikáciu identity (pokus $attempt)…"
    sleep 10
  done
  az role assignment create "${args[@]}"
}

# Začiatok OIDC subjectu, ktorý GitHub posiela. Nové repozitáre majú nemenný tvar
# s ID vlastníka a repa (repo:owner@123/name@456), staršie repo:owner/name.
# Chybu gh api neprehĺtame - zlý prefix by pri opakovanom behu pokazil funkčné credentials.
oidc_sub="$(gh api "repos/$REPO/actions/oidc/customization/sub")" \
  || { echo "Nepodarilo sa načítať OIDC nastavenie repozitára $REPO (gh api)" >&2; exit 1; }
if [[ "$(jq -r '.use_default' <<<"$oidc_sub")" != "true" ]]; then
  echo "Repozitár $REPO má vlastný tvar OIDC subjectu (include_claim_keys) - skript ho nepodporuje" >&2
  exit 1
fi
SUB_PREFIX="$(jq -r '.sub_claim_prefix // empty' <<<"$oidc_sub")"
SUB_PREFIX="${SUB_PREFIX:-repo:$REPO}"
info "OIDC subject: $SUB_PREFIX:…"

# federated_subjects <env> → OIDC subjects, ktoré smú získať token za danú identitu.
federated_subjects() {
  local env="$1"
  echo "$SUB_PREFIX:environment:$(gh_env "$env")"
  # Joby bez GitHub environment (build image, prepare) bežia na main → test identita.
  [[ "$env" == "test" ]] && echo "$SUB_PREFIX:ref:refs/heads/main"
  # Workflow teardown.yml maže obe RG, každú vlastnou identitou (bez schvaľovania produkcie).
  [[ -n "$EXPIRES_ON" ]] && echo "$SUB_PREFIX:environment:teardown"
  return 0
}

# ---------------------------------------------------------------------------
step "Subscription"
az account set --subscription "$SUBSCRIPTION_ID"
TENANT_ID="$(az account show --query tenantId -o tsv)"
ok "$(az account show --query name -o tsv) ($SUBSCRIPTION_ID), tenant $TENANT_ID"

step "Resource providers"
for ns in Microsoft.App Microsoft.ContainerRegistry Microsoft.OperationalInsights Microsoft.Insights \
  Microsoft.ManagedIdentity Microsoft.Sql Microsoft.ServiceBus Microsoft.Storage Microsoft.Web Microsoft.Cache; do
  state="$(az provider show -n "$ns" --query registrationState -o tsv 2>/dev/null || echo NotRegistered)"
  if [[ "$state" != "Registered" ]]; then
    az provider register -n "$ns" -o none
    info "$ns: registrácia spustená"
  else
    ok "$ns"
  fi
done

step "Resource groups"
for env in "${ENVIRONMENTS[@]}"; do
  rg_tags=(application=zrnko managed-by=bicep purpose=fri-uniza-demo environment="$env")
  # `group create` prepíše všetky tagy - bez --expires-on zachováme existujúci dátum.
  expires="$EXPIRES_ON"
  if [[ -z "$expires" && "$(az group exists -n "rg-zrnko-$env" -o tsv)" == "true" ]]; then
    expires="$(az group show -n "rg-zrnko-$env" --query "tags.expiresOn" -o tsv)"
  fi
  [[ -n "$expires" ]] && rg_tags+=(expiresOn="$expires")
  az group create -n "rg-zrnko-$env" -l "$LOCATION" --tags "${rg_tags[@]}" -o none
  ok "rg-zrnko-$env ($LOCATION${expires:+, zmaže sa $expires})"
done

# Bez asociatívnych polí — skript má bežať aj v bash 3.2 (predvolený na macOS).
set_id() { printf -v "$1_$2" '%s' "$3"; }   # set_id CLIENT_ID test <hodnota>
get_id() { local v="$1_$2"; echo "${!v}"; }  # get_id CLIENT_ID test

step "Identita pre GitHub Actions (režim: $MODE)"
for env in "${ENVIRONMENTS[@]}"; do
  rg="rg-zrnko-$env"
  if [[ "$MODE" == "identity" ]]; then
    name="id-zrnko-github-$env"
    az identity create -n "$name" -g "$rg" -l "$LOCATION" --tags application=zrnko purpose=github-actions -o none
    set_id CLIENT_ID "$env" "$(az identity show -n "$name" -g "$rg" --query clientId -o tsv)"
    set_id PRINCIPAL_ID "$env" "$(az identity show -n "$name" -g "$rg" --query principalId -o tsv)"
    ok "$name (clientId $(get_id CLIENT_ID "$env"))"

    i=0
    while IFS= read -r subject; do
      i=$((i + 1))
      cred="github-$(gh_env "$env")-$i"
      [[ "$subject" == *":environment:teardown" ]] && cred="github-teardown"
      current="$(az identity federated-credential show -n "$cred" --identity-name "$name" -g "$rg" --query subject -o tsv 2>/dev/null || true)"
      if [[ "$current" == "$subject" ]]; then
        ok "federated credential $cred už existuje"
      elif [[ -n "$current" ]]; then
        az identity federated-credential update -n "$cred" --identity-name "$name" -g "$rg" \
          --issuer "https://token.actions.githubusercontent.com" \
          --subject "$subject" --audiences "api://AzureADTokenExchange" -o none
        ok "federated credential $cred opravená → $subject"
      else
        az identity federated-credential create -n "$cred" --identity-name "$name" -g "$rg" \
          --issuer "https://token.actions.githubusercontent.com" \
          --subject "$subject" --audiences "api://AzureADTokenExchange" -o none
        ok "federated credential $cred → $subject"
      fi
    done < <(federated_subjects "$env")
  else
    display="zrnko-github-$env"
    app_id="$(az ad app list --display-name "$display" --query "[0].appId" -o tsv)"
    if [[ -z "$app_id" ]]; then
      app_id="$(az ad app create --display-name "$display" --query appId -o tsv)"
      ok "app registration $display vytvorená"
    else
      ok "app registration $display už existuje"
    fi
    sp_id="$(az ad sp show --id "$app_id" --query id -o tsv 2>/dev/null || az ad sp create --id "$app_id" --query id -o tsv)"
    set_id CLIENT_ID "$env" "$app_id"
    set_id PRINCIPAL_ID "$env" "$sp_id"

    i=0
    while IFS= read -r subject; do
      i=$((i + 1))
      cred="github-$(gh_env "$env")-$i"
      params="$(jq -cn --arg name "$cred" --arg subject "$subject" \
        '{name: $name, issuer: "https://token.actions.githubusercontent.com", subject: $subject, audiences: ["api://AzureADTokenExchange"]}')"
      current="$(az ad app federated-credential show --id "$app_id" --federated-credential-id "$cred" --query subject -o tsv 2>/dev/null || true)"
      if [[ "$current" == "$subject" ]]; then
        ok "federated credential $cred už existuje"
      elif [[ -n "$current" ]]; then
        az ad app federated-credential update --id "$app_id" --federated-credential-id "$cred" --parameters "$params" -o none
        ok "federated credential $cred opravená → $subject"
      else
        az ad app federated-credential create --id "$app_id" --parameters "$params" -o none
        ok "federated credential $cred → $subject"
      fi
    done < <(federated_subjects "$env")
  fi
done

step "Role assignments"
for env in "${ENVIRONMENTS[@]}"; do
  scope="$(az group show -n "rg-zrnko-$env" --query id -o tsv)"
  info "deployer $env → rg-zrnko-$env"
  assign_role "$(get_id PRINCIPAL_ID "$env")" "$ROLE_CONTRIBUTOR" "$scope"
  assign_role "$(get_id PRINCIPAL_ID "$env")" "$ROLE_RBAC_ADMIN" "$scope" "$RBAC_CONDITION"
done
# Prod deployer importuje otestované image z test ACR (build once, deploy many).
test_scope="$(az group show -n rg-zrnko-test --query id -o tsv)"
info "deployer prod → rg-zrnko-test (len čítanie + pull image)"
assign_role "$(get_id PRINCIPAL_ID prod)" "$ROLE_READER" "$test_scope"
assign_role "$(get_id PRINCIPAL_ID prod)" "$ROLE_ACR_PULL" "$test_scope"

step "GitHub environments a secrets ($REPO)"
main_only_policy='{"protected_branches":false,"custom_branch_policies":true}'

allow_main_only() { # <environment> - pridá pravidlo pre main, ak ešte nie je
  local existing
  existing="$(gh api "repos/$REPO/environments/$1/deployment-branch-policies" --jq '.branch_policies[].name')"
  if ! grep -qx main <<<"$existing"; then
    gh api -X POST "repos/$REPO/environments/$1/deployment-branch-policies" \
      -f name=main -f type=branch --silent
  fi
}

jq -cn --argjson p "$main_only_policy" '{deployment_branch_policy: $p}' \
  | gh api -X PUT "repos/$REPO/environments/test" --input - --silent
allow_main_only test
ok "environment test (nasadenie len z main)"

production_body="$(jq -cn --argjson p "$main_only_policy" '{deployment_branch_policy: $p}')"
if [[ "$APPROVER_SELF" == true ]]; then
  me="$(gh api user --jq .id)"
  production_body="$(jq -cn --argjson id "$me" --argjson p "$main_only_policy" \
    '{reviewers: [{type: "User", id: $id}], deployment_branch_policy: $p}')"
fi
gh api -X PUT "repos/$REPO/environments/production" --input - --silent <<<"$production_body"
allow_main_only production
ok "environment production (nasadenie len z main$([[ "$APPROVER_SELF" == true ]] && echo ", schvaľuješ ty"))"

set_secrets() { # <scope args...>
  gh secret set AZURE_CLIENT_ID --body "$1" "${@:2}"
  gh secret set AZURE_TENANT_ID --body "$TENANT_ID" "${@:2}"
  gh secret set AZURE_SUBSCRIPTION_ID --body "$SUBSCRIPTION_ID" "${@:2}"
}
set_secrets "$(get_id CLIENT_ID test)" --repo "$REPO"
ok "repo secrets (joby bez environment → test identita)"
set_secrets "$(get_id CLIENT_ID test)" --repo "$REPO" --env test
ok "environment test secrets"
set_secrets "$(get_id CLIENT_ID prod)" --repo "$REPO" --env production
ok "environment production secrets"

if [[ -n "$EXPIRES_ON" ]]; then
  jq -cn --argjson p "$main_only_policy" '{deployment_branch_policy: $p}' \
    | gh api -X PUT "repos/$REPO/environments/teardown" --input - --silent
  allow_main_only teardown
  gh secret set AZURE_CLIENT_ID_TEST --body "$(get_id CLIENT_ID test)" --repo "$REPO" --env teardown
  gh secret set AZURE_CLIENT_ID_PROD --body "$(get_id CLIENT_ID prod)" --repo "$REPO" --env teardown
  gh secret set AZURE_TENANT_ID --body "$TENANT_ID" --repo "$REPO" --env teardown
  gh secret set AZURE_SUBSCRIPTION_ID --body "$SUBSCRIPTION_ID" --repo "$REPO" --env teardown
  gh workflow enable teardown.yml --repo "$REPO" >/dev/null 2>&1 || true
  ok "environment teardown (len z main) - teardown.yml zmaže RG $EXPIRES_ON večer"
fi

# ---------------------------------------------------------------------------
cat <<EOF

$(printf '\033[1;32m')Hotovo.$(printf '\033[0m') Ďalšie kroky:

  1. GitHub → Settings → Environments → production → Required reviewers
     (ak si nepoužil --approver-self). Pri privátnom repe treba GitHub Team/Enterprise.
  2. Voliteľne secret ANTHROPIC_API_KEY (AI review PR):  gh secret set ANTHROPIC_API_KEY -R $REPO
  3. Voliteľne secret CHAOS_KEY (kľúč pre /api/warehouse/chaos):  gh secret set CHAOS_KEY -R $REPO
  4. Spusti infra:   gh workflow run infra.yml -R $REPO -f environment=test
                     gh workflow run infra.yml -R $REPO -f environment=prod
  5. Spusti deploy:  gh workflow run deploy.yml -R $REPO   (alebo push do main → CI → Deploy)
  6. Po prvom deployi ešte raz Infra (zapne HTTP health probes pre reálne image).

Identity pre GitHub Actions:
  test: $(get_id CLIENT_ID test)
  prod: $(get_id CLIENT_ID prod)
EOF
