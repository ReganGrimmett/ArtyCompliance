import type {
ComplianceDeepLink
} from "./complianceDeepLinkModel"


export type NavigationAction =
"OpenObject"
|
"OpenWorkspace"
|
"ApplyFilter"


export interface ComplianceNavigationAction {

action:NavigationAction

target:ComplianceDeepLink

}


export function createNavigationAction(
target:ComplianceDeepLink
):ComplianceNavigationAction {

return {

action:"OpenObject",

target

}

}
