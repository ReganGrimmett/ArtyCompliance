export type ProviderAdministrationAction = {

id:string

label:string

requiredCapability:
"canManageAdmin"
|
"canManageOrganizations"

}


export const providerAdministrationActions:

ProviderAdministrationAction[] = [

{
id:"create-provider-user",
label:"Create Provider User",
requiredCapability:"canManageAdmin",
},

{
id:"update-provider-role",
label:"Update Provider Role",
requiredCapability:"canManageAdmin",
},

{
id:"grant-organization-access",
label:"Grant Organization Access",
requiredCapability:"canManageOrganizations",
},

{
id:"view-provider-audit",
label:"View Provider Audit",
requiredCapability:"canManageAdmin",
},

]
