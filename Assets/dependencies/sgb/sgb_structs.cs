using System;

namespace Casms.Scenegraphbus
{
    //============================
    // Colours
    //============================
    //public class SGBVecRGB_f
    //{
    //    public SGBVecRGB_f() { }
    //    public SGBVecRGB_f(float r_, float g_, float b_) { r = r_; g = g_; b = b_; }

    //    public float r;
    //    public float g;
    //    public float b;
    //};

    public class SGBVecRGB_d
    {
        public SGBVecRGB_d() { }
        public SGBVecRGB_d(double r_, double g_, double b_) { r = r_; g = g_; b = b_; }

        public double r;
        public double g;
        public double b;
    };
    //============================

    //============================
    // 3D Vectors
    //============================
    //public class SGBVec3_f
    //{
    //    public SGBVec3_f() { }
    //    public SGBVec3_f(float x_, float y_, float z_) { x = x_; y = y_; z = z_; }

    //    public float x;
    //    public float y;
    //    public float z;
    //};

    public struct SGBVec3_d
    {
        public SGBVec3_d(double x_, double y_, double z_) { x = x_; y = y_; z = z_; }

        public double x;
        public double y;
        public double z;

        // TODO: Add to others
        public static SGBVec3_d operator +(SGBVec3_d v1, SGBVec3_d v2)
        {
            return new SGBVec3_d(v1.x + v2.x, v1.y + v2.y, v1.z + v2.z);
        }
        public static SGBVec3_d operator -(SGBVec3_d v1, SGBVec3_d v2)
        {
            return new SGBVec3_d(v1.x - v2.x, v1.y - v2.y, v1.z - v2.z);
        }
        public static SGBVec3_d operator /(SGBVec3_d v1, double d)
        {
            return new SGBVec3_d(v1.x / d, v1.y / d, v1.z / d);
        }
        public static SGBVec3_d Abs(SGBVec3_d v1)
        {
            return new SGBVec3_d(Math.Abs(v1.x), Math.Abs(v1.y), Math.Abs(v1.z));
        }
        public static double Length(SGBVec3_d v)
        {
            return Math.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z);
        }
        public static bool IsSimilar(SGBVec3_d v1, SGBVec3_d v2, double tol)
        {
            return (Length(v1 - v2) < tol);
        }
    };

    //============================
    // 4D Vectors
    //============================
    //public class SGBVec4_f
    //{
    //    public SGBVec4_f() { }
    //    public SGBVec4_f(float w_, float x_, float y_, float z_) { w = w_; x = x_; y = y_; z = z_; }

    //    public float w;
    //    public float x;
    //    public float y;
    //    public float z;
    //};

    public class SGBVec4_d
    {
        public SGBVec4_d() { }
        public SGBVec4_d(double x_, double y_, double z_, double w_) {  x = x_; y = y_; z = z_; w = w_; }

        public double w;
        public double x;
        public double y;
        public double z;
    };


    //============================
    // Quaternions
    //============================
    //public class SGBQuat_f
    //{
    //    public SGBQuat_f(){}
    //    public SGBQuat_f(float x_, float y_, float z_, float w_,) {  x = x_; y = y_; z = z_; w = w_;}

    //    public float w;
    //    public float x;
    //    public float y;
    //    public float z;
    //};

    public class SGBQuat_d
    {
        public SGBQuat_d() { x = 1.0; }
        public SGBQuat_d(double x_, double y_, double z_, double w_) {  x = x_; y = y_; z = z_; w = w_; }

        public double w;
        public double x;
        public double y;
        public double z;

        // https://uk.mathworks.com/help/aeroblks/quaternionnorm.html
        public double Norm()
        {
            return (w*w + x*x + y*y + z*z);
        }

        // https://uk.mathworks.com/help/aeroblks/quaternionmodulus.html
        public double Modulus()
        {
            return Math.Sqrt(Norm());
        }

        // https://uk.mathworks.com/help/aeroblks/quaternionnormalize.html
        public void Normalize()
        {
            double d = Modulus();
            w /= d;
            x /= d;
            y /= d;
            z /= d;
        }

        // https://uk.mathworks.com/help/aeroblks/quaternionrotation.html
        //public SGBVec3_d RotateVector(SGBVec3_d v1)
        //{
        //    return new SGBVec3_d(, -x, -y, -z);
        //}

        // https://uk.mathworks.com/help/aeroblks/quaternionconjugate.html
        public SGBQuat_d Conj()
        {
            return new SGBQuat_d(+w, -x, -y, -z);
        }

        //// https://uk.mathworks.com/help/aeroblks/quaternioninverse.html
        //public SGBQuat_d Inverse()
        //{
        //    double n = Norm();
        //    SGBQuat_d c = Conj();
        //    return c / n;
        //}

        // https://gamedev.stackexchange.com/questions/75072/how-can-i-compare-two-quaternions-for-logical-equality
        public static bool IsSimilar(SGBQuat_d q1, SGBQuat_d q2, double tol)
        {
            q1.Normalize();
            q2.Normalize();
            return Math.Abs(Dot(q1, q2)) > (1 - tol);
        }

        public static double Dot(SGBQuat_d v1, SGBQuat_d v2)
        {
            return (v1.x * v2.x + v1.y * v2.y + v1.z * v2.z + v1.w * v2.w);
        }

        public static void QuatAdd(SGBQuat_d v1, SGBQuat_d v2, ref SGBQuat_d t)
        {
            t.x = v1.x + v2.x;
            t.y = v1.y + v2.y;
            t.z = v1.z + v2.z;
            t.w = v1.w + v2.w;
        }
        //public static SGBQuat_d operator +(SGBQuat_d v1, SGBQuat_d v2)
        //{
        //    return new SGBQuat_d(v1.x + v2.x, v1.y + v2.y, v1.z + v2.z, v1.w + v2.w);
        //}
        //public static SGBQuat_d operator -(SGBQuat_d v1, SGBQuat_d v2)
        //{
        //    return new SGBQuat_d(v1.x - v2.x, v1.y - v2.y, v1.z - v2.z, v1.w - v2.w);
        //}
        //public static SGBQuat_d operator /(SGBQuat_d v1, double d)
        //{
        //    return new SGBQuat_d(v1.x / d, v1.y / d, v1.z / d, v1.w / d);
        //}

        //public static SGBQuat_d operator *(double a, SGBQuat_d b)
        //{
        //    return new SGBQuat_d(a * b.x, a * b.y, a * b.z, a * b.w);
        //}
        //public static SGBQuat_d operator *(SGBQuat_d a, double b)
        //{
        //    return new SGBQuat_d(b * a.x, b * a.y, b * a.z, b * a.w);
        //}

        // https://uk.mathworks.com/help/aeroblks/quaternionmultiplication.html
        public static void QuatMult(double a, SGBQuat_d b, ref SGBQuat_d t)
        {
            t.x = a * b.x;
            t.y = a * b.y;
            t.z = a * b.z;
            t.w = a * b.w;
        }

        // https://uk.mathworks.com/help/aeroblks/quaternionmultiplication.html
        public static void QuatMult(SGBQuat_d q, SGBQuat_d r, ref SGBQuat_d t)
        {
            // w == 0, x==1, y==2, z==3
            // t0 = (r0q0 - r1q1 - r2q2 - r3q3);
            // t1 = (r0q1 + r1q0 - r2q3 + r3q2);
            // t2 = (r0q2 + r1q3 + r2q0 - r3q1);
            // t3 = (r0q3 - r1q2 + r2q1 + r3q0);

            t.w = (r.w * q.w - r.x * q.x - r.y * q.y - r.z * q.z);
            t.x = (r.w * q.x + r.x * q.w - r.y * q.z + r.z * q.y);
            t.y = (r.w * q.y + r.x * q.z + r.y * q.w - r.z * q.x);
            t.z = (r.w * q.z - r.x * q.y + r.y * q.x + r.z * q.w);
        }

        // https://uk.mathworks.com/help/aeroblks/quaternionmultiplication.html
        public static SGBQuat_d operator*(SGBQuat_d q, SGBQuat_d r)
        {
            // w == 0, x==1, y==2, z==3
            // t0 = (r0q0 - r1q1 - r2q2 - r3q3);
            // t1 = (r0q1 + r1q0 - r2q3 + r3q2);
            // t2 = (r0q2 + r1q3 + r2q0 - r3q1);
            // t3 = (r0q3 - r1q2 + r2q1 + r3q0);

            SGBQuat_d t = new SGBQuat_d();
            t.w = (r.w * q.w - r.x * q.x - r.y * q.y - r.z * q.z);
            t.x = (r.w * q.x + r.x * q.w - r.y * q.z + r.z * q.y);
            t.y = (r.w * q.y + r.x * q.z + r.y * q.w - r.z * q.x);
            t.z = (r.w * q.z - r.x * q.y + r.y * q.x + r.z * q.w);
            return t;
        }

        //// https://uk.mathworks.com/help/aeroblks/quaterniondivision.html
        //public static SGBQuat_d operator /(SGBQuat_d q, SGBQuat_d r)
        //{
        //    // w == 0, x==1, y==2, z==3
        //    // t0 = (r0q0 - r1q1 - r2q2 - r3q3);
        //    // t1 = (r0q1 + r1q0 - r2q3 + r3q2);
        //    // t2 = (r0q2 + r1q3 + r2q0 - r3q1);
        //    // t3 = (r0q3 - r1q2 + r2q1 + r3q0);

        //    SGBQuat_d t = new SGBQuat_d();
        //    double denominator = r.Norm();
        //    t.w = (r.w * q.w + r.x * q.x + r.y * q.y + r.z * q.z) / denominator;
        //    t.x = (r.w * q.x - r.x * q.w - r.y * q.z + r.z * q.y) / denominator;
        //    t.y = (r.w * q.y + r.x * q.z - r.y * q.w - r.z * q.x) / denominator;
        //    t.z = (r.w * q.z - r.x * q.y + r.y * q.x - r.z * q.w) / denominator;
        //    return t;
        //}

        //// http://www.euclideanspace.com/physics/kinematics/angularvelocity/
        public static void ExtrapolateOrientation(double dt_sec, SGBQuat_d q1, SGBVec3_d av1, ref SGBQuat_d q2)
        {
            double MIN_DT_STEP = 0.01;  // 100Hz
            int MAX_ALLOWED_STEPS = 1000;  // 10 seconds @ 100Hz

            int steps_required = (int) Math.Ceiling(dt_sec / MIN_DT_STEP);
            if (steps_required > MAX_ALLOWED_STEPS)
            {
                steps_required = MAX_ALLOWED_STEPS;
            }
            double step_dt_sec = dt_sec / steps_required;

            SGBQuat_d qav1 = new SGBQuat_d(av1.x, av1.y, av1.z, 0.0);
            SGBQuat_d temp_q1 = new SGBQuat_d(q1.x, q1.y, q1.z, q1.w);
            SGBQuat_d temp_dq = new SGBQuat_d();
            SGBQuat_d dq_dt = new SGBQuat_d();
            for (int N = 0; N < steps_required; N++)
            {
                QuatMult(qav1, temp_q1, ref dq_dt);
                QuatMult(0.5, dq_dt, ref dq_dt);
                QuatMult(step_dt_sec, dq_dt, ref temp_dq);  // recursive (need to normalize each step???)
                QuatAdd(temp_dq, temp_q1, ref temp_q1);
            }
            q2 = temp_q1;
            q2.Normalize();

            //SGBQuat_d qav1 = new SGBQuat_d(av1.x, av1.y, av1.z, 0.0);
            //SGBQuat_d dq_dt = 0.5 * qav1 * q1;
            //q2 = dq_dt * dt_sec + q1;
        }

        //// http://www.euclideanspace.com/physics/kinematics/angularvelocity/
        public static void ExtrapolateOrientation(double t1_sec, SGBQuat_d q1, SGBVec3_d av1, double t2_sec, ref SGBQuat_d q2)
        {
            double dt_sec = t2_sec - t1_sec;
            ExtrapolateOrientation(dt_sec, q1, av1, ref q2);
        }
    };
}
