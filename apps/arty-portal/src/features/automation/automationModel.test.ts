import {
describe,
expect,
it,
} from "vitest"



describe(
"automation model",
()=>{


it(
"supports enabled rules",
()=>{

const rule =
{

trigger:"Finding.Created",

action:"Notification",

enabled:true,

}



expect(
rule.enabled
)
.toBe(true)


expect(
rule.trigger
)
.toBe("Finding.Created")

})


}
)
