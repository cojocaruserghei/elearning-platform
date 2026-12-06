import type { ClassroomChatMessage } from './types'

/**
 * True when the message shared a document (017 data-model.md `ClassroomMessage`). A message is text, a
 * material, or both; once the material is deleted its link is set to null, so a message with no text and
 * no material is a material that is no longer available.
 */
export function isMaterialMessage(message: ClassroomChatMessage): boolean {
    return (message.sharedMaterial !== undefined && message.sharedMaterial !== null) || message.content.trim() === ''
}
