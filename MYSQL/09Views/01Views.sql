-- VIEWS:

-- 1. Create a "Dashboard" View (The most common use case)
-- Use case: The UI needs to display a grid of every member's progress on every topic.
CREATE OR REPLACE VIEW vw_memberprogressdashboard AS
SELECT
    m.member_id,
    m.member_name,
    COALESCE(b.batch_name, 'Unassigned') AS batch_name,
    mo.module_name,
    t.topic_name,
    p.status,
    p.hours_spent,
    t.target_hours,
    p.jr_reconcile,
    p.sr_reconcile
FROM progress p
JOIN members m ON p.member_id = m.member_id
LEFT JOIN batches b ON m.batch_id = b.batch_id
JOIN topics t ON p.topic_id = t.topic_id
JOIN modules mo ON t.module_id = mo.module_id
WHERE m.is_active = 1
  AND mo.is_active = 1
  AND t.is_active = 1;

SELECT * FROM vw_MemberProgressDashboard WHERE member_id = 1;