import {
    BookOpen,
    BookUser,
    CalendarClock,
    CalendarPlus,
    CalendarX,
    CircleAlert,
    FileText,
    Mail,
    MessageCircleQuestion,
    MessageSquareReply,
    Radio,
    UserMinus,
    UserPlus,
    Video,
} from 'lucide-react'
import type { LucideIcon } from 'lucide-react'

/** One icon per notification type, shared by the list and the toasts (022). */
export const notificationIcons: Record<string, LucideIcon> = {
    DailyDigest: CalendarClock,
    SessionScheduled: CalendarPlus,
    SessionRescheduled: CalendarClock,
    SessionCancelled: CalendarX,
    MaterialAdded: FileText,
    FaqUpdated: BookOpen,
    MaterialRejected: CircleAlert,
    RecordingAvailable: Video,
    InvitationReceived: Mail,
    SessionStarted: Radio,
    StudentEnrolled: UserPlus,
    CourseAssigned: BookUser,
    CourseUnassigned: UserMinus,
    StudentQuestion: MessageCircleQuestion,
    QuestionAnswered: MessageSquareReply,
}
