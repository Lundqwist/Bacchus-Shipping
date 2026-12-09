import React, { useRef } from 'react';
import { FaFacebookF, FaInstagram, FaTiktok } from 'react-icons/fa';
import { FaXTwitter } from 'react-icons/fa6';
import { t } from '../i18n';

const socialLinks = [
  { name: 'Facebook', href: 'https://www.facebook.com/', Icon: FaFacebookF, color: '#1877f2' },
  { name: 'X', href: 'https://x.com/', Icon: FaXTwitter, color: '#ffffff' },
  { name: 'Tweet', href: 'https://tweet.app/', logo: 'https://tweet.app/images/home/bird-blue.webp' },
  { name: 'Instagram', href: 'https://www.instagram.com/', Icon: FaInstagram, color: '#e4405f' },
  { name: 'TikTok', href: 'https://www.tiktok.com/', Icon: FaTiktok, color: '#25f4ee' },
];

const SocialMediaLinks: React.FC = () => {
  const dialogRef = useRef<HTMLDialogElement>(null);

  return (
    <>
      <button
        type="button"
        className="text-left underline decoration-gold underline-offset-2 hover:text-gold-light"
        onClick={() => dialogRef.current?.showModal()}
      >
        {t('Social Media')}
      </button>
      <dialog
        ref={dialogRef}
        aria-labelledby="social-media-title"
        className="social-media-dialog max-h-[90vh] w-[calc(100%-2rem)] max-w-md rounded-xl border border-gold/40 bg-navy p-6 text-cream shadow-2xl"
        onKeyDown={(event) => {
          if (event.key === 'Escape') {
            event.preventDefault();
            event.currentTarget.close();
          }
        }}
        onClick={(event) => {
          const bounds = event.currentTarget.getBoundingClientRect();
          const clickedInside =
            bounds.left <= event.clientX &&
            event.clientX <= bounds.right &&
            bounds.top <= event.clientY &&
            event.clientY <= bounds.bottom;
          if (!clickedInside) event.currentTarget.close();
        }}
      >
        <div className="mb-5 flex items-start justify-between gap-4">
          <div>
            <h2 id="social-media-title" className="font-serif text-2xl font-bold text-gold">
              {t('Social Media')}
            </h2>
            <p className="mt-1 text-sm text-cream/75">{t('Visit our pages')}</p>
          </div>
          <button
            type="button"
            className="rounded-md px-2 py-1 text-2xl leading-none text-cream hover:bg-navy-light hover:text-gold-light"
            aria-label={t('Close social media links')}
            onClick={() => dialogRef.current?.close()}
          >
            <span aria-hidden="true">&times;</span>
          </button>
        </div>
        <ul className="grid grid-cols-2 gap-3 sm:grid-cols-3">
          {socialLinks.map(({ name, href, Icon, color, logo }) => (
            <li key={name}>
              <a
                href={href}
                target="_blank"
                rel="noopener noreferrer"
                className="flex h-full flex-col items-center justify-center gap-2 rounded-lg border border-gold/20 bg-white/5 px-3 py-4 text-sm font-medium hover:bg-navy-light focus-visible:text-gold-light"
              >
                {Icon ? (
                  Icon({
                    'aria-hidden': true,
                    className: 'h-7 w-7',
                    style: { color },
                  })
                ) : (
                  <img src={logo} alt="" aria-hidden="true" className="h-7 w-auto" />
                )}
                <span>{name}</span>
              </a>
            </li>
          ))}
        </ul>
      </dialog>
    </>
  );
};

export default SocialMediaLinks;
