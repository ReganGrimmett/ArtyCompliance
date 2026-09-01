import {
describe,
expect,
it,
} from "vitest"

import {
providerAdministrationActions,
} from "./providerAdministrationActionModel"


describe(
"provider administration action contract",
()=>{


it(
"requires administrative capability for provider user actions",
()=>{

const action =
providerAdministrationActions.find(
item =>
item.id === "create-provider-user",
)


expect(
action?.requiredCapability,
)
.toBe(
"canManageAdmin",
)

})


it(
"requires organization capability for access grants",
()=>{

const action =
providerAdministrationActions.find(
item =>
item.id === "grant-organization-access",
)


expect(
action?.requiredCapability,
)
.toBe(
"canManageOrganizations",
)

})


},
)

describe(
"provider administration action coverage",
()=>{


it(
"defines all provider administration workflows",
()=>{

expect(
providerAdministrationActions.length,
)
.toBe(4)

})


},
)

describe(
"provider administration action coverage",
()=>{


it(
"defines all provider administration workflows",
()=>{

expect(
providerAdministrationActions.length,
)
.toBe(4)

})


},
)
