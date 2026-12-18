import { Link, NavLink, useMatch } from 'react-router-dom';
import { Icon } from '../../shared/ui';
import styles from './AppNavigation.module.css';

const tabs = [
  { to: '/timeline', label: 'Treningi', icon: 'run' },
  { to: '/statistics', label: 'Statystyki', icon: 'chart' },
  { to: '/profile', label: 'Profil', icon: 'user' },
] as const;

export function AppNavigation() {
  const activity = useMatch('/activities/:activityId');

  return (
    <nav className={styles.navigation} aria-label="Nawigacja główna">
      {tabs.map(({ to, label, icon }) => {
        const content = <><Icon name={icon} /><span>{label}</span></>;
        return activity && to === '/timeline' ? (
          <Link key={to} to={to} className={styles.link} aria-current="location">{content}</Link>
        ) : (
          <NavLink key={to} to={to} className={styles.link}>{content}</NavLink>
        );
      })}
    </nav>
  );
}
