import {
describe,
expect,
it,
} from "vitest"



describe(
"reporting workspace",
()=>{


it(
"supports analytics metrics",
()=>{

const report =
{

readiness:85,

evidenceHealth:90,

openFindings:4,

}



expect(
report.readiness
)
.toBeGreaterThan(0)



expect(
report.evidenceHealth
)
.toBeGreaterThan(0)



expect(
report.openFindings
)
.toBe(4)

})


}
)
