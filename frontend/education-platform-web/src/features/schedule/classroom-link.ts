/**
 * Where Join goes for a Live session (010 research R8). The classroom page doesn't exist yet (004 Gap 12),
 * so this returns null and Join stays hidden. When 004's frontend adds its route, change this one function
 * to return `/classrooms/${liveClassroomId}`.
 */
export function classroomPath(liveClassroomId: string): string | null {
    void liveClassroomId

    return null
}
