using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace Porject_Deliverable_4
{
    public partial class Form1 : Form
    {
        private MySqlDataAdapter adaptador;
        private DataTable tablaGlobal;
        // Se recomienda usar el patrón 'using' para las conexiones, por lo que 
        // no es necesario declarar 'conexion' y 'cadenaConexion' como campos de clase.
        string cadenaConexion = "Server=localhost; Database=biblioteca_eer; Uid=root; Pwd=root;";

        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e) // BOTON CONECTAR
        {
            try
            {
                // Usamos 'using' para garantizar que la conexión se cierre.
                using (MySqlConnection conexion = new MySqlConnection(cadenaConexion))
                {
                    conexion.Open();
                    MessageBox.Show("Conexión exitosa con la base de datos MySQL.");

                    // Obtener y mostrar los nombres de todas las tablas
                    string query = "SHOW TABLES;";
                    MySqlCommand cmd = new MySqlCommand(query, conexion);
                    MySqlDataReader reader = cmd.ExecuteReader();

                    comboBox1.Items.Clear();

                    while (reader.Read())
                    {
                        comboBox1.Items.Add(reader[0].ToString());
                    }

                    reader.Close();
                } // La conexión se cierra automáticamente aquí.

                if (comboBox1.Items.Count > 0)
                    comboBox1.SelectedIndex = 0; // Selecciona la primera tabla automáticamente
            }
            catch (Exception ex)
            {
                MessageBox.Show(" Error al conectar: " + ex.Message);
            }
        }

        private void button3_Click(object sender, EventArgs e) // BOTON INSERTAR (¡SEGURO!)
        {
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Selecciona una tabla.");
                return;
            }

            string tabla = comboBox1.SelectedItem.ToString();

            try
            {
                using (MySqlConnection con = new MySqlConnection(cadenaConexion))
                {
                    con.Open();

                    List<string> columnas = new List<string>();
                    List<string> nombresParametros = new List<string>();
                    MySqlCommand cmd = new MySqlCommand();
                    cmd.Connection = con;

                    // CORRECCIÓN: Buscar dentro de panel1
                    foreach (Control control in panel1.Controls)
                    {
                        if (control is TextBox txt)
                        {
                            // Buscar el nombre de la columna (quitar "txt" del inicio si existe)
                            string nombreColumna = txt.Name;
                            if (nombreColumna.StartsWith("txt", StringComparison.OrdinalIgnoreCase))
                            {
                                nombreColumna = nombreColumna.Substring(3);
                            }

                            // Si el TextBox está vacío, omitirlo
                            if (string.IsNullOrWhiteSpace(txt.Text))
                                continue;

                            string nombreParametro = "@" + nombreColumna;

                            columnas.Add($"`{nombreColumna}`");
                            nombresParametros.Add(nombreParametro);
                            cmd.Parameters.AddWithValue(nombreParametro, txt.Text);
                        }
                    }

                    if (columnas.Count == 0)
                    {
                        MessageBox.Show("No se encontraron campos con datos para insertar. Asegúrate de llenar al menos un campo.");
                        return;
                    }

                    // Construir la consulta
                    string query =
                        $"INSERT INTO `{tabla}` ({string.Join(",", columnas)}) VALUES ({string.Join(",", nombresParametros)});";

                    cmd.CommandText = query;
                    cmd.ExecuteNonQuery();

                    MessageBox.Show("Registro insertado correctamente.");

                    // Limpiar los TextBox después de insertar
                    foreach (Control control in panel1.Controls)
                    {
                        if (control is TextBox txt)
                        {
                            txt.Clear();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error insertando: " + ex.Message);
            }
        }

        private void button2_Click(object sender, EventArgs e) // BOTON CONSULTAR
        {
            if (comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Selecciona una tabla primero.");
                return;
            }

            try
            {
                string tablaSeleccionada = comboBox1.SelectedItem.ToString();

                // Usamos 'using' para garantizar que la conexión se cierre.
                using (MySqlConnection conexion = new MySqlConnection(cadenaConexion))
                {
                    conexion.Open();

                    string consulta = $"SELECT * FROM `{tablaSeleccionada}`;";
                    MySqlCommand comando = new MySqlCommand(consulta, conexion);

                    adaptador = new MySqlDataAdapter(comando);
                    MySqlCommandBuilder builder = new MySqlCommandBuilder(adaptador);

                    tablaGlobal = new DataTable();
                    adaptador.Fill(tablaGlobal);

                    dataGridView1.DataSource = tablaGlobal;
                } // La conexión se cierra automáticamente aquí.
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar datos: " + ex.Message);
            }
        }

        private void button5_Click(object sender, EventArgs e) // BOTON ELIMINAR/DESACTIVAR (SEGURO)
        {
            if (comboBox1.SelectedItem == null || dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("Selecciona una tabla y una fila para eliminar.");
                return;
            }

            string tabla = comboBox1.SelectedItem.ToString();
            DataGridViewRow fila = dataGridView1.CurrentRow;

            try
            {
                // Verifica que haya datos y que la fila no sea nula
                if (tablaGlobal == null || fila == null)
                {
                    MessageBox.Show("No hay datos o fila seleccionada.");
                    return;
                }

                // Se asume la primera columna como Clave Primaria (PK)
                string pkNombre = tablaGlobal.Columns[0].ColumnName;
                object pkValor = fila.Cells[pkNombre].Value;

                bool tieneIsActive = tablaGlobal.Columns.Contains("IsActive");

                string query;

                // Eliminación lógica o física
                if (tieneIsActive)
                {
                    query = $"UPDATE `{tabla}` SET `IsActive` = 0 WHERE `{pkNombre}` = @pkvalor;";
                }
                else
                {
                    query = $"DELETE FROM `{tabla}` WHERE `{pkNombre}` = @pkvalor;";
                }

                // Usamos 'using' para la conexión y comandos
                using (MySqlConnection con = new MySqlConnection(cadenaConexion))
                {
                    con.Open();
                    MySqlCommand cmd = new MySqlCommand(query, con);

                    // Usamos parámetro para insertar el valor de forma segura
                    cmd.Parameters.AddWithValue("@pkvalor", pkValor);
                    cmd.ExecuteNonQuery();
                } // La conexión se cierra automáticamente aquí.

                // Reflejar el cambio en la tabla mostrada
                tablaGlobal.Rows.RemoveAt(fila.Index);

                MessageBox.Show(tieneIsActive
                    ? "Registro desactivado correctamente."
                    : "Registro eliminado correctamente.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al eliminar/desactivar: " + ex.Message);
            }
        }

        private void button4_Click(object sender, EventArgs e) // BOTON GUARDAR CAMBIOS
        {
            if (tablaGlobal == null)
            {
                MessageBox.Show("No hay datos cargados para guardar.");
                return;
            }

            try
            {
                // Usamos 'using' para garantizar que la conexión se cierre.
                using (MySqlConnection conexion = new MySqlConnection(cadenaConexion))
                {
                    conexion.Open();

                    // El adaptador y el builder se crearon en button2_Click.
                    // Adaptador.Update maneja automáticamente los comandos INSERT, UPDATE y DELETE.
                    adaptador.Update(tablaGlobal);

                    MessageBox.Show("Cambios guardados correctamente.");
                } // La conexión se cierra automáticamente aquí.
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar los cambios: " + ex.Message);
            }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
