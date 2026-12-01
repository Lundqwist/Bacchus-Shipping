import React from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { Role } from '../api';
import { useAuth } from '../auth';
import { t } from '../i18n';
import { isAgeConfirmed, usePageMeta } from '../site';
import { Loading, PageHeading, primaryButton } from './ui';

const nextParam = (location: ReturnType<typeof useLocation>) =>
  encodeURIComponent(location.pathname + location.search);

/** Shop pages need the "Are you of legal drinking age?" answer first. */
export const RequireAge: React.FC<{ children: React.ReactElement }> = ({ children }) => {
  const location = useLocation();
  if (!isAgeConfirmed()) {
    return <Navigate to={`/age-check?next=${nextParam(location)}`} replace />;
  }
  return children;
};

const NoAccess: React.FC<{ roles: Role[] }> = ({ roles }) => {
  usePageMeta({ title: t('No access'), description: t('This page is for staff only.'), noindex: true });
  return (
    <div className="mx-auto max-w-lg text-center">
      <PageHeading title={t('This door is for staff')}>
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
export const RequireAuth: React.FC<{ children: React.ReactElement; roles?: Role[]; loginAs?: string }> = ({
  children,
  roles,
  loginAs,
}) => {
  const { user, loading } = useAuth();
  const location = useLocation();
  if (loading) return <Loading />;
  if (!user) {
    const as = loginAs ? `&as=${loginAs}` : '';
    return <Navigate to={`/login?next=${nextParam(location)}${as}`} replace />;
  }
  if (roles && !roles.includes(user.role)) return <NoAccess roles={roles} />;
  return children;
};
