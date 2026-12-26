import { readFileSync } from "node:fs";
import { summarize } from "./src/report.js";

console.table(summarize(JSON.parse(readFileSync(0, "utf8"))));
