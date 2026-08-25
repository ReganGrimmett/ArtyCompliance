import {

guiSecurityReviewChecks,

} from "./guiSecurityReviewModel"



export function getPendingSecurityReviewCount(){

return guiSecurityReviewChecks.filter(

item=>item.status!=="pass"

).length

}
