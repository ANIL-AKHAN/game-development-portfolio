namespace G03.Core
{
    // Camera behind the receiving player, looking at the middle of the goal.
    // World X is depth; world Y is left/right on screen. The inverse drives aiming.
    public static class GoalCamera
    {
        public static Point2 Project(Point2 world, int position)
        {
            Point2 origin = CareerSession.OriginFor(position);
            double depth = (world.x - origin.x) / (ShotSimulation.GoalX - origin.x);
            double denominator = 1 + .8 * depth;
            double center = origin.y + (32 - origin.y) * depth;
            return new Point2(.5 + (world.y - center) * .028 / denominator,
                .14 + 1.18 * depth / denominator);
        }

        public static Point2 Unproject(Point2 screen, int position)
        {
            Point2 origin = CareerSession.OriginFor(position);
            double q = (screen.y - .14) / 1.18;
            double depth = q / (1 - .8 * q);
            double center = origin.y + (32 - origin.y) * depth;
            return new Point2(origin.x + depth * (ShotSimulation.GoalX - origin.x),
                center + (screen.x - .5) * (1 + .8 * depth) / .028);
        }

        public static Point2 AimPull(Point2 worldDelta, int position)
        {
            // About 100 logical screen pixels gives full power from either receiving position.
            double distance = ShotSimulation.GoalX - CareerSession.OriginFor(position).x;
            return worldDelta * (180 / distance);
        }
    }
}
