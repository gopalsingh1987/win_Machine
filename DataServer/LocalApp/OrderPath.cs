using System;
using System.Collections.Generic;
using System.Text;
using System.IO;
using System.Data;


public class OrderPath
{
    private string _strPrefix1 = "";
    public string strPrefix1
    {
        set { _strPrefix1 = value; }
        get { return _strPrefix1; }
    }
    private string _strPrefix2 = "";
    public string strPrefix2
    {
        set { _strPrefix2 = value; }
        get { return _strPrefix2; }
    }
    

    public void GeneralLog(string exp)
    {
        try
        {

            if (Util.getApp("CreateLog") == "1")
            {

                //if (!Directory.Exists("D:/A15/Import"))
                //    Directory.CreateDirectory("D:/A15" + "/Import");

               


                FileStream fs;
                StreamWriter sw;
                //********************Autoview_Ultra**************************
                string fname = Util.getApp("OrderPathBAK")+"/" + _strPrefix1 + ".DNL";
                //********************A15**************************
             //   string fname = Util.getApp("OrderPathBAK") + "/" + _strPrefix1 + ".txt";
                //********************HumaStar**************************
             //   string fname = Util.getApp("OrderPathBAK") + "/" + _strPrefix1 + ".astm";
                if (System.IO.File.Exists(fname))
                {
                    sw = File.AppendText(fname);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();

                }
                else
                {
                    fs = File.Create(fname);
                    sw = new StreamWriter(fs);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();
                    fs.Close();

                }
            }
        }
        catch (Exception ex)
        
        
        { 
        
        
        
        }
    }


    public void GeneralLog1(string exp)
    {
        try
        {

            if (Util.getApp("CreateLog") == "1")
            {

                //if (!Directory.Exists("D:/A15/Import"))
                //    Directory.CreateDirectory("D:/A15" + "/Import");




                FileStream fs;
                StreamWriter sw;
                string fname = Util.getApp("OrderPathTRA") + "/" + _strPrefix2 + ".TRA";
                if (System.IO.File.Exists(fname))
                {
                    sw = File.AppendText(fname);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();

                }
                else
                {
                    fs = File.Create(fname);
                    sw = new StreamWriter(fs);
                    sw.WriteLine(exp);
                    sw.Close();
                    sw.Dispose();
                    fs.Close();

                }
            }
        }
        catch (Exception ex)
        {



        }
    }



}

