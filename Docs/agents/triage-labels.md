# Triage Labels

The skills speak in terms of five canonical triage roles. This file maps those roles to the actual label strings used in this repo's issue tracker.

| Label in mattpocock/skills | Label in our tracker | Meaning                                  |
| -------------------------- | -------------------- | ---------------------------------------- |
| `needs-triage`             | `needs-triage`       | Maintainer needs to evaluate this issue  |
| `needs-info`               | `needs-info`         | Waiting on reporter for more information |
| `ready-for-agent`          | `ready-for-agent`    | Fully specified, ready for an AFK agent  |
| `ready-for-human`          | `ready-for-human`    | Requires human implementation            |
| `wontfix`                  | `wontfix`            | Will not be actioned                     |

## Wayfinder labels

`wayfinder:` labels mark exploration maps and their tickets. They are decisions,
not implementation work — never combine one with a triage label above.

| Label                  | Meaning                                                          |
| ---------------------- | ---------------------------------------------------------------- |
| `wayfinder:map`        | The exploration map: one issue holding Notes / Decisions / Fog    |
| `wayfinder:research`   | Ticket type: investigate unknowns                                |
| `wayfinder:prototype`  | Ticket type: build a throwaway prototype                         |
| `wayfinder:grilling`   | Ticket type: grill the plan until the gaps surface               |
| `wayfinder:task`       | Ticket type: plain implementation work                           |

When a skill mentions a role (e.g. "apply the AFK-ready triage label"), use the corresponding label string from the table above.

Edit the "Label in our tracker" column to match whatever vocabulary you actually use.
