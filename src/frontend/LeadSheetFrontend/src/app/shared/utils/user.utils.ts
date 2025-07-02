export interface User {
  fullName?: string;
  firstName?: string;
  lastName?: string;
  userName?: string;
  email?: string;
}

/**
 * Generates avatar initials based on user's email.
 */

export function generateUserAvatarTextByUserName(email: string): string {
  return email.substring(0, 2).toUpperCase();
}

/**
 * Generates avatar initials based on user's full name, username, or email.
 */
export function generateUserAvatarText(user: User): string {
  if (!user) {
    return '??';
  }

  // Prioritize fullName
  if (user.fullName) {
    const nameParts = user.fullName
      .split(' ')
      .filter((part) => part.length > 0);
    if (nameParts.length > 1) {
      return (
        nameParts[0].charAt(0) + nameParts[nameParts.length - 1].charAt(0)
      ).toUpperCase();
    } else if (nameParts.length === 1) {
      return nameParts[0].substring(0, 2).toUpperCase();
    }
  }

  // Fallback to userName
  if (user.userName) {
    return user.userName.substring(0, 2).toUpperCase();
  }

  // Fallback to email
  if (user.email) {
    return user.email.substring(0, 2).toUpperCase();
  }

  // Default fallback
  return '??';
}

/**
 * Formats the user's name using fullName, or firstName + lastName.
 */
export function formatUserName(user: User): string {
  if (user.fullName && user.fullName.trim()) {
    return user.fullName.trim();
  }

  const first = user.firstName?.trim() ?? '';
  const last = user.lastName?.trim() ?? '';

  if (first && last) {
    return `${first} ${last}`;
  } else if (first) {
    return first;
  } else if (last) {
    return last;
  }

  return 'Unknown User';
}
