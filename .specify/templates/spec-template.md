# Feature Specification: [FEATURE NAME]

**Feature Branch**: `[###-feature-name]`

**Created**: [DATE]

**Status**: Draft

**Input**: User description: "$ARGUMENTS"

## User Scenarios & Testing *(mandatory)*

<!--
  IMPORTANT: User stories should be PRIORITIZED as user journeys ordered by importance.
  Each user story/journey must be INDEPENDENTLY TESTABLE - meaning if you implement just ONE of them,
  you should still have a viable MVP (Minimum Viable Product) that delivers value.

  Assign priorities (P1, P2, P3, etc.) to each story, where P1 is the most critical.
  Think of each story as a standalone slice of functionality that can be:
  - Developed independently
  - Tested independently
  - Deployed independently
  - Demonstrated to users independently
-->

### User Story 1 - [Brief Title] (Priority: P1)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently - e.g., "Can be fully tested by [specific action] and delivers [specific value]"]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]
2. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

### User Story 2 - [Brief Title] (Priority: P2)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

### User Story 3 - [Brief Title] (Priority: P3)

[Describe this user journey in plain language]

**Why this priority**: [Explain the value and why it has this priority level]

**Independent Test**: [Describe how this can be tested independently]

**Acceptance Scenarios**:

1. **Given** [initial state], **When** [action], **Then** [expected outcome]

---

[Add more user stories as needed, each with an assigned priority]

### Edge Cases

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right edge cases.
-->

- What happens when [boundary condition]?
- How does system handle [error scenario]?

## Requirements *(mandatory)*

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right functional requirements.
-->

### Functional Requirements

- **FR-001**: System MUST [specific capability, e.g., "allow users to create accounts"]
- **FR-002**: System MUST [specific capability, e.g., "validate email addresses"]
- **FR-003**: Users MUST be able to [key interaction, e.g., "reset their password"]
- **FR-004**: System MUST [data requirement, e.g., "persist user preferences"]
- **FR-005**: System MUST [behavior, e.g., "log all security events"]

*Example of marking unclear requirements:*

- **FR-006**: System MUST authenticate users via [NEEDS CLARIFICATION: auth method not specified - email/password, SSO, OAuth?]
- **FR-007**: System MUST retain user data for [NEEDS CLARIFICATION: retention period not specified]

### Key Entities *(include if feature involves data)*

- **[Entity 1]**: [What it represents, key attributes without implementation]
- **[Entity 2]**: [What it represents, relationships to other entities]

<!--
  Existing EducationPlatform entities: Course, CourseSession, Enrollment, LiveClassroom,
  ClassroomMessage (src/EducationPlatform.Domain/Entities) and ApplicationUser (Identity).
  Say whether each entity is NEW or an EXTENSION of an existing one, and list any new
  lifecycle states (enums in src/EducationPlatform.Domain/Enums).
-->

## Roles & Access *(mandatory)*

<!--
  The platform has three roles: Admin, Teacher, Student. Authorization policies are
  AdminOnly, TeacherOrAdmin and AuthenticatedUser. State who may do what, including
  ownership rules (e.g., "only the teacher who owns the course").
-->

| Action | Admin | Teacher | Student | Ownership rule |
|--------|-------|---------|---------|----------------|
| [action] | [✅/❌] | [✅/❌/own only] | [✅/❌/enrolled only] | [e.g., course.TeacherId == current user] |

## Business Rules & State Transitions *(include if the feature changes entity status)*

<!--
  List allowed transitions and what happens when a transition is not allowed.
  Existing examples: Course Draft → Published → Archived; an enrollment can be withdrawn.
  Each rejected transition becomes an explicit error (typically HTTP 409).
-->

- **BR-001**: [e.g., "Only a Draft course can be published; otherwise the request is rejected as a conflict"]

## API Surface *(include if the feature exposes or changes HTTP behavior)*

<!--
  Describe the user-visible operations, not their implementation. The plan maps them
  to FastEndpoints under src/EducationPlatform.Api/Endpoints/<Feature>/.
-->

| Operation | Who | Outcome on success | Failure outcomes |
|-----------|-----|--------------------|------------------|
| [e.g., Publish a course] | [Teacher (owner), Admin] | [Course becomes visible to students] | [Not found, Forbidden, Not in Draft] |

## Data & Migrations *(include if the feature stores new data)*

- **New or changed data**: [what must be persisted]
- **Existing data**: [how current rows are handled, e.g., default values or backfill]
- **Retention / deletion**: [rules, or "N/A"]

## Frontend Experience *(include if the feature has UI)*

<!--
  Screens live in frontend/education-platform-web (React). All user-facing text must be
  translatable into en, ro and ru.
-->

- **Screens / routes affected**: [e.g., Courses list, Course details]
- **Who sees it**: [role-gated via RoleProtectedRoute? which roles?]
- **Empty / loading / error states**: [what the user sees in each]
- **Localization**: [new text to translate into en / ro / ru]

## Realtime Behavior *(include if the feature touches live classrooms)*

- **Live updates**: [what changes must reach connected users without a refresh (SignalR)]
- **Audio/video**: [any LiveKit room behavior: who can join, publish, or is removed]

## Success Criteria *(mandatory)*

<!--
  ACTION REQUIRED: Define measurable success criteria.
  These must be technology-agnostic and measurable.
-->

### Measurable Outcomes

- **SC-001**: [Measurable metric, e.g., "Users can complete account creation in under 2 minutes"]
- **SC-002**: [Measurable metric, e.g., "System handles 1000 concurrent users without degradation"]
- **SC-003**: [User satisfaction metric, e.g., "90% of users successfully complete primary task on first attempt"]
- **SC-004**: [Business metric, e.g., "Reduce support tickets related to [X] by 50%"]

## Assumptions

<!--
  ACTION REQUIRED: The content in this section represents placeholders.
  Fill them out with the right assumptions based on reasonable defaults
  chosen when the feature description did not specify certain details.
-->

- [Assumption about target users, e.g., "Users have stable internet connectivity"]
- [Assumption about scope boundaries, e.g., "Mobile support is out of scope for v1"]
- [Assumption about data/environment, e.g., "Existing authentication system will be reused"]
- [Dependency on existing system/service, e.g., "Reuses the existing Identity login and the AuthenticatedUser policy"]
