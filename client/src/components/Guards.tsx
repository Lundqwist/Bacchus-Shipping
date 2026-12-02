// "Guards": wrappers that decide whether a page may be shown. If not, they send the visitor
// somewhere else first (the age question or the login page). Used in App.tsx around the pages.
import React from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { Role } from '../api';
import { useAuth } from '../auth';
import { t } from '../i18n';
import { isAgeConfirmed, usePageMeta } from '../site';
import { Loading, PageHeading, primaryButton } from './ui';

// The current address, made safe to put inside another address as ?next=...
// so the visitor can be sent back here afterwards.
// ReturnType<typeof useLocation> = "whatever type useLocation() returns".
const nextParam = (location: ReturnType<typeof useLocation>) =>
  encodeURIComponent(location.pathname + location.search);

/** Shop pages need the "Are you of legal drinking age?" answer first. */
export const RequireAge: React.FC<{ children: React.ReactElement }> = ({ children }) => {
  const location = useLocation();
  if (!isAgeConfirmed()) {
    // <Navigate> sends the browser to another page. "replace" means the Back button skips this page.
    return <Navigate to={`/age-check?next=${nextParam(location)}`} replace />;
  }
  // Allowed: show the page that was wrapped.
  return children;
};

/** Shown when a signed-in user doesn't have the role a page needs. */
const NoAccess: React.FC<{ roles: Role[] }> = ({ roles }) => {
  usePageMeta({ title: t('No access'), description: t('This page is for staff only.'), noindex: true });
  return (
    <div className="mx-auto max-w-lg text-center">
      <PageHeading title={t('This door is for staff')}>
        {/* e.g. "This page is for driver accounts." – the role names are translated and joined with "or". */}
        {t('This page is for {roles} accounts. You are signed in with a different role.', {
          roles: roles.map((r) => t(r).toLowerCase()).join(t(' or ')),
        })}
      </PageHeading>
      <Link to="/shop" className={primaryButton}>
        {t('Go to the shop')}
      </Link>
    </div>
  );
};

/** Signed-in users only; with `roles`, only those roles. Others go to the login page and come back. */
// loginAs ("staff" or "driver") makes the login page show a staff-flavoured heading.
export const RequireAuth: React.FC<{ children: React.ReactElement; roles?: Role[]; loginAs?: string }> = ({
  children,
  roles,
  loginAs,
}) => {
  const { user, loading } = useAuth();
  const location = useLocation();
  // Still asking the server who is logged in: wait instead of sending them to the login page too early.
  if (loading) return <Loading />;
  if (!user) {
    const as = loginAs ? `&as=${loginAs}` : '';
    return <Navigate to={`/login?next=${nextParam(location)}${as}`} replace />;
  }
  if (roles && !roles.includes(user.role)) return <NoAccess roles={roles} />;
  return children;
};
