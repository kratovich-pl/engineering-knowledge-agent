# Data sources

Every document and dataset in this repository is listed here with its origin and licence. Only public-domain or openly released documents and synthetic data are allowed (see `CLAUDE.md`). Nothing comes from an employer or customer.

## Document corpus (`corpus/`)

18 documents: 5 public-domain handbooks (PDF, about 690 pages) and 13 synthetic documents (Markdown, about 10 000 words).

### Public documents (`corpus/public/`)

US Department of Energy Fundamentals Handbooks. They are works of the US federal government, so they are not protected by copyright in the US (17 U.S.C. § 105), and each carries **"Distribution Statement A. Approved for public release; distribution is unlimited."** on its cover. Downloaded from energy.gov on 2026-12-04.

| File | Document | Topics relevant to the catalog | Pages | Source | SHA-256 |
|---|---|---|---|---|---|
| `doe-hdbk-1018-1-93-mechanical-science-vol1.pdf` | DOE-HDBK-1018/1-93, Mechanical Science, Vol. 1 of 2 (1993) | Centrifugal pumps, NPSH, cavitation, pump curves, heat exchangers | 122 | [energy.gov](https://www.energy.gov/documents/doe-hdbk-1018-93vol1) | `c1e37601164acf95cbaecad93b1db9841ad8d7670bf30a4fdd6ff0a87c6a0070` |
| `doe-hdbk-1018-2-93-mechanical-science-vol2.pdf` | DOE-HDBK-1018/2-93, Mechanical Science, Vol. 2 of 2 (1993) | Valves (butterfly, check), filters and strainers, air compressors, hydraulics | 130 | [energy.gov](https://www.energy.gov/documents/doe-hdbk-1018-93vol2) | `f569f8de24e0c9b23fa8f5c965c3d0740daa5e41db0f029ad8e3893d3fd9e2fd` |
| `doe-hdbk-1013-1-92-instrumentation-control-vol1.pdf` | DOE-HDBK-1013/1-92, Instrumentation and Control, Vol. 1 of 2 (1992) | Temperature, pressure, level and flow detectors | 132 | [energy.gov](https://www.energy.gov/documents/doe-hdbk-1013-92-vol1) | `da491ea2d042a857b146e5ae0531b81a7833d9cae1080ca24630a50d5f6fcd32` |
| `doe-hdbk-1013-2-92-instrumentation-control-vol2.pdf` | DOE-HDBK-1013/2-92, Instrumentation and Control, Vol. 2 of 2 (1992) | Position indication, process control, controllers, valve actuators | 168 | [energy.gov](https://www.energy.gov/documents/doe-hdbk-1013-92-vol2) | `def9cbd98d40f56dd78c508ae4564ce2afabfe6c1ab8d74c458353009f3083a6` |
| `doe-hdbk-1011-4-92-electrical-science-vol4.pdf` | DOE-HDBK-1011/4-92, Electrical Science, Vol. 4 of 4 (1992) | AC induction motors, transformers, test instruments, circuit breakers, motor controllers | 142 | [energy.gov](https://www.energy.gov/sites/default/files/2026-04/DOE-HDBK-1011-92_VOL4.pdf) | `061802bb0f89583a5efbce7514fb3b49afe915caffd5f4a5a5c74bbefa2093dd` |

The PDFs are committed rather than downloaded at build time: the evals in CI must not depend on external links, and energy.gov has already moved some of these files once. The hashes let anyone check a file against the official copy.

The handbooks were written for DOE facility operators in the early 1990s. They are good for fundamentals (how a pump, valve, motor or transmitter works) but say nothing about the specific products in the catalog. That gap is intentional: the evals can test whether the agent combines general knowledge from the handbooks with product facts from the synthetic documents and the PLM API, and whether it cites the right source for each.

### Considered and not included

| Document | Reason |
|---|---|
| DOE, *Improving Pumping System Performance: A Sourcebook for Industry*, 2nd ed. (2006) | Prepared by contractors (LBNL, Resource Dynamics) with the Hydraulic Institute; no public-domain or distribution statement in the document, so the licence is unclear |
| DOE, *Improving Motor and Drive System Performance: A Sourcebook for Industry* (2014) | Prepared by contractors (WSU, NREL) with the Copper Development Association; same reason |
| OSHA 3170 *Safeguarding Equipment and Protecting Employees from Amputations*, OSHA 3120 *Control of Hazardous Energy (Lockout/Tagout)* | Public domain and a good fit, but osha.gov refuses automated downloads (HTTP 403). Can be added by hand later; the lockout/tagout topic is covered by the synthetic procedure DOC-40012 |
| Manufacturer manuals and datasheets (pumps, drives, PLCs) | Copyrighted, no redistribution licence |
| ISO / EN / DIN standards | Copyrighted and sold by the standards bodies; only referenced by number |

### Synthetic documents (`corpus/synthetic/`)

Written for this project and released under the repository's MIT licence. The products, company, people, sites and figures are fictitious; the engineering values are plausible but are not design data. Every document has YAML front matter (`number`, `revision`, `title`, `type`, `state`, `parts`) that links it to part numbers in the synthetic PLM data, so the agent can move between documents and the PLM API (for example: "which documents apply to the parts affected by CR-000007?").

| File | Type | Main parts | Change requests mentioned |
|---|---|---|---|
| `DOC-40001-bps-2x4-iom-manual.md` | Manual | Booster pump skid ASM-10010 | CR-000009 |
| `DOC-40002-cpu-80-200-pump-datasheet.md` | Datasheet | Centrifugal pump ASM-10002 | CR-000001, CR-000005, CR-000007 |
| `DOC-40003-mechanical-seal-replacement.md` | Procedure | Mechanical seal PUR-30088 | — |
| `DOC-40004-bearing-replacement-lubrication.md` | Procedure | Bearings PUR-30080/81, UCP208, UCT205 | — |
| `DOC-40005-shaft-alignment.md` | Procedure | Pump unit ASM-10004, jaw coupling ASM-10003 | CR-000008 |
| `DOC-40006-control-cabinet-specification.md` | Specification | Control cabinet ASM-10009 | CR-000003, CR-000006 |
| `DOC-40007-vfd-parameter-sets.md` | Specification | VFDs PUR-30114, PUR-30115 | — |
| `DOC-40008-bc-500-conveyor-manual.md` | Manual | Belt conveyor ASM-10017 | CR-000004, CR-000011 |
| `DOC-40009-belt-tracking-tensioning.md` | Procedure | Belt PUR-30096, tail pulley ASM-10014 | — |
| `DOC-40010-bps-2x4-fat-report.md` | TestReport | Pump skid ASM-10010 | — |
| `DOC-40011-tightening-torques.md` | Specification | Standard fasteners (ISO 4017, ISO 4762) | — |
| `DOC-40012-lockout-tagout-procedure.md` | Procedure | Pump skid and conveyor isolation points | — |
| `DOC-40013-pump-shaft-failure-analysis.md` | TestReport | Pump shaft MFG-20002 | CR-000007 |

The documents cross-reference each other (DOC-xxxxx) the way real technical documentation does, so retrieval questions can need more than one document.

## Eval dataset

The questions and reference answers in `evals/golden.yaml` were written for this project about the documents and the PLM data above. MIT licence.

## PLM data

The parts, BOMs and change requests in the PLM database are synthetic and generated deterministically by `src/EngineeringKnowledgeAgent.PlmApi/Data/Seed/PlmSeedData.cs`. MIT licence, like the rest of the repository.
