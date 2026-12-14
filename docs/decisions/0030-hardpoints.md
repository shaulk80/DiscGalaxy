# 0030: Hardpoints: each slot fires from its gun pod

Date: 2026-12-14. M8 task 2, issue #18. The owner answered the open points on 2026-12-13 (`docs/plan.md`, M8); Claude proposed the rest in this task's pull request.

- **Where the hardpoints live:** in the slot entries of `hulls.json` (decision 0029): its `pod` and its `mount`. Nothing new in the data. Core `Hardpoint` is the pair; each `WeaponSlot` in a fight carries the one of its hull slot.
- **Turrets turn full circle and aim from the pod (owner):** a turret's shot leaves its pod along the line from the pod to the mouse point, so two turrets converge on the cursor. No arc limit. When the mouse is on the pod itself, it fires along the nose.
- **A fixed mount fires along the nose,** wherever the mouse is; the pilot aims it by turning the ship. No hull has one yet (task 3 brings the first).
- **Everything starts at the pod:** rounds (with the ship's velocity, as before), beams, missiles and the muzzle flashes. A beam's `range` now counts from its pod, not from the ship's center (decision 0007). A missile still locks the target nearest the mouse point.
- **Drawing:** each slot draws its own short gun on its pod, pointing along its aim (it was one gun at the ship's center). A muzzle flash keeps its offset from the ship's center while it lasts, so it rides along with a moving ship.
- **Rejected:** aiming from the ship's center and only starting the shot at the pod (the guns would be parallel and both miss a small target by the pod's distance); limiting a turret's arc to the side of the hull it sits on (owner: full circle).
- **Revisit when:** a hull's guns sit so far apart that convergence at close range feels wrong, or the M14 playtest asks for arcs.
