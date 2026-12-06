/**
 * Where Join goes for a Live session (010 research R8). 017 added the classroom page, so Join now shows
 * on the Schedule for everyone it was already planned for.
 */
export function classroomPath(liveClassroomId: string): string {
    return `/classrooms/${liveClassroomId}`
}

/** The read-only chat of a finished session (017 FR-011a). */
export function classroomChatPath(classroomId: string): string {
    return `/classrooms/${classroomId}/chat`
}
