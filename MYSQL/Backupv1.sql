CREATE DATABASE  IF NOT EXISTS `trainingtracker` /*!40100 DEFAULT CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci */ /*!80016 DEFAULT ENCRYPTION='N' */;
USE `trainingtracker`;
-- MySQL dump 10.13  Distrib 8.0.42, for Win64 (x86_64)
--
-- Host: 127.0.0.1    Database: trainingtracker
-- ------------------------------------------------------
-- Server version	8.0.42

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `batch_modules`
--

DROP TABLE IF EXISTS `batch_modules`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `batch_modules` (
  `batch_module_id` int NOT NULL AUTO_INCREMENT,
  `batch_id` int NOT NULL,
  `module_id` int NOT NULL,
  `assigned_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`batch_module_id`),
  UNIQUE KEY `uq_batch_module` (`batch_id`,`module_id`),
  KEY `fk_bm_module` (`module_id`),
  CONSTRAINT `fk_bm_batch` FOREIGN KEY (`batch_id`) REFERENCES `batches` (`batch_id`),
  CONSTRAINT `fk_bm_module` FOREIGN KEY (`module_id`) REFERENCES `modules` (`module_id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `batch_modules`
--

LOCK TABLES `batch_modules` WRITE;
/*!40000 ALTER TABLE `batch_modules` DISABLE KEYS */;
/*!40000 ALTER TABLE `batch_modules` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `batches`
--

DROP TABLE IF EXISTS `batches`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `batches` (
  `batch_id` int NOT NULL AUTO_INCREMENT,
  `batch_name` varchar(100) NOT NULL,
  `start_date` date NOT NULL,
  `end_date` date DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `is_active` tinyint(1) DEFAULT '1',
  PRIMARY KEY (`batch_id`),
  UNIQUE KEY `batch_name` (`batch_name`),
  CONSTRAINT `check_batch_dates` CHECK (((`end_date` is null) or (`end_date` >= `start_date`)))
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `batches`
--

LOCK TABLES `batches` WRITE;
/*!40000 ALTER TABLE `batches` DISABLE KEYS */;
INSERT INTO `batches` VALUES (1,'July 2026 Training Batch','2026-07-01',NULL,'2026-08-15 04:01:18','2026-08-15 04:01:18',1);
/*!40000 ALTER TABLE `batches` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `discussions`
--

DROP TABLE IF EXISTS `discussions`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `discussions` (
  `discussion_id` int NOT NULL AUTO_INCREMENT,
  `batch_id` int NOT NULL,
  `topic_id` int DEFAULT NULL,
  `member_id` int NOT NULL,
  `parent_id` int DEFAULT NULL,
  `message` text NOT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `is_active` tinyint NOT NULL DEFAULT '1',
  PRIMARY KEY (`discussion_id`),
  KEY `fk_discussion_parent` (`parent_id`),
  KEY `idx_discussion_batch` (`batch_id`),
  KEY `idx_discussion_topic` (`topic_id`),
  KEY `idx_discussion_member` (`member_id`),
  CONSTRAINT `fk_discussion_batch` FOREIGN KEY (`batch_id`) REFERENCES `batches` (`batch_id`),
  CONSTRAINT `fk_discussion_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`),
  CONSTRAINT `fk_discussion_parent` FOREIGN KEY (`parent_id`) REFERENCES `discussions` (`discussion_id`),
  CONSTRAINT `fk_discussion_topic` FOREIGN KEY (`topic_id`) REFERENCES `topics` (`topic_id`)
) ENGINE=InnoDB AUTO_INCREMENT=13 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `discussions`
--

LOCK TABLES `discussions` WRITE;
/*!40000 ALTER TABLE `discussions` DISABLE KEYS */;
INSERT INTO `discussions` VALUES (1,1,3,1,NULL,'Difference between CREATE TABLE and ALTER TABLE when adding a NOT NULL column with existing data?','2026-08-15 04:46:27','2026-12-14 16:08:47',1),(2,1,9,2,NULL,'When should we use WHERE vs HAVING in a query with GROUP BY?','2026-08-15 04:46:27','2026-12-14 16:08:47',1),(3,1,14,3,NULL,'Does INNER JOIN drop rows if the foreign key value is NULL on either side?','2026-08-15 04:46:27','2026-12-14 16:08:47',1),(4,1,NULL,2,NULL,'Can someone share good practice questions for JOINs before tomorrow session?','2026-08-15 04:46:27','2026-12-14 16:08:47',1),(5,1,17,1,NULL,'For Aggregate Functions, is COUNT(*) different from COUNT(column_name) in terms of performance?','2026-08-15 04:46:27','2026-12-14 16:08:47',1),(6,1,3,4,1,'ALTER TABLE modifies an existing table; adding NOT NULL without a DEFAULT fails if rows already exist. Use DEFAULT or backfill first.','2026-08-15 04:46:35','2026-12-14 16:08:47',1),(7,1,9,4,2,'WHERE filters rows before grouping, HAVING filters groups after aggregation — cannot use HAVING for non-aggregated column filters efficiently.','2026-08-15 04:46:35','2026-12-14 16:08:47',1),(8,1,14,5,3,'Yes, INNER JOIN excludes rows where the join condition does not match on either side, including NULLs.','2026-08-15 04:46:35','2026-12-14 16:08:47',1),(9,1,NULL,3,4,'I found a few practice sets in the shared drive, will share the link in batch group.','2026-08-15 04:46:35','2026-12-14 16:08:47',1),(10,1,17,4,5,'COUNT(*) counts all rows including NULLs, COUNT(column_name) skips NULLs in that column — performance difference is usually negligible in MySQL.','2026-08-15 04:46:35','2026-12-14 16:08:47',1);
/*!40000 ALTER TABLE `discussions` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `members`
--

DROP TABLE IF EXISTS `members`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `members` (
  `member_id` int NOT NULL AUTO_INCREMENT,
  `member_name` varchar(100) NOT NULL,
  `email` varchar(100) NOT NULL,
  `password` varchar(255) NOT NULL,
  `batch_id` int DEFAULT NULL,
  `role_id` int NOT NULL,
  `phone_no` varchar(20) DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `is_active` tinyint NOT NULL DEFAULT '1',
  PRIMARY KEY (`member_id`),
  UNIQUE KEY `email` (`email`),
  KEY `idx_member_batch` (`batch_id`),
  KEY `idx_member_role` (`role_id`),
  CONSTRAINT `fk_member_batch` FOREIGN KEY (`batch_id`) REFERENCES `batches` (`batch_id`),
  CONSTRAINT `fk_member_role` FOREIGN KEY (`role_id`) REFERENCES `roles` (`role_id`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `members`
--

LOCK TABLES `members` WRITE;
/*!40000 ALTER TABLE `members` DISABLE KEYS */;
INSERT INTO `members` VALUES (1,'Milan','milan@gmail.com','abcdefgh',1,3,NULL,'2026-08-15 03:59:39','2026-08-15 03:59:39',1),(2,'test1','test1@gmail.com','abcdefgh',1,3,NULL,'2026-08-15 03:59:39','2026-08-15 03:59:39',1),(3,'test2','test2@gmail.com','abcdefgh',1,3,NULL,'2026-08-15 03:59:39','2026-08-15 03:59:39',1),(4,'test_reconcilor','test3@gmail.com','abcdefgh',1,2,NULL,'2026-08-15 03:59:39','2026-08-15 03:59:39',1),(5,'test_admin','test4@gmail.com','abcdefgh',1,2,NULL,'2026-08-15 03:59:39','2026-09-28 12:38:53',1),(6,'Ravi Shah','ravi@example.com','hashed_pw_here',1,2,NULL,'2026-09-28 12:30:33','2026-09-28 12:30:33',1);
/*!40000 ALTER TABLE `members` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `modules`
--

DROP TABLE IF EXISTS `modules`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `modules` (
  `module_id` int NOT NULL AUTO_INCREMENT,
  `module_name` varchar(100) NOT NULL,
  `description` varchar(255) DEFAULT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `is_active` tinyint NOT NULL DEFAULT '1',
  PRIMARY KEY (`module_id`),
  UNIQUE KEY `module_name` (`module_name`)
) ENGINE=InnoDB AUTO_INCREMENT=8 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `modules`
--

LOCK TABLES `modules` WRITE;
/*!40000 ALTER TABLE `modules` DISABLE KEYS */;
INSERT INTO `modules` VALUES (1,'MySQL','Database Management','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(2,'C#','Programming Language','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(3,'.NET Framework','API Development','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(4,'.NET Core','Modern Backend','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(5,'HTML/CSS','Frontend','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(6,'JavaScript','Frontend Programming','2026-08-15 04:01:28','2026-08-15 04:01:28',1),(7,'DevExtreme','UI Components','2026-08-15 04:01:28','2026-08-15 04:01:28',1);
/*!40000 ALTER TABLE `modules` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `progress`
--

DROP TABLE IF EXISTS `progress`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `progress` (
  `progress_id` int NOT NULL AUTO_INCREMENT,
  `member_id` int NOT NULL,
  `topic_id` int NOT NULL,
  `hours_spent` decimal(5,2) DEFAULT '0.00',
  `status` enum('Not Started','In Progress','Completed') DEFAULT 'Not Started',
  `completed_on` date DEFAULT NULL,
  `jr_reconcile` enum('Pending','Approved','Rejected') DEFAULT 'Pending',
  `sr_reconcile` enum('Pending','Approved','Rejected') DEFAULT 'Pending',
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `jr_reconciler_id` int DEFAULT NULL,
  `jr_approved_on` timestamp NULL DEFAULT NULL,
  `sr_reconciler_id` int DEFAULT NULL,
  `sr_approved_on` timestamp NULL DEFAULT NULL,
  PRIMARY KEY (`progress_id`),
  UNIQUE KEY `uq_progress_member_topic` (`member_id`,`topic_id`),
  KEY `fk_progress_topic` (`topic_id`),
  KEY `idx_progress_jr_reconciler` (`jr_reconciler_id`),
  KEY `idx_progress_sr_reconciler` (`sr_reconciler_id`),
  KEY `idx_progress_jr_reconcile` (`jr_reconcile`),
  KEY `idx_progress_sr_reconcile` (`sr_reconcile`),
  KEY `idx_progress_status` (`status`),
  CONSTRAINT `fk_jr_reconciler` FOREIGN KEY (`jr_reconciler_id`) REFERENCES `members` (`member_id`),
  CONSTRAINT `fk_progress_member` FOREIGN KEY (`member_id`) REFERENCES `members` (`member_id`),
  CONSTRAINT `fk_progress_topic` FOREIGN KEY (`topic_id`) REFERENCES `topics` (`topic_id`),
  CONSTRAINT `fk_sr_reconciler` FOREIGN KEY (`sr_reconciler_id`) REFERENCES `members` (`member_id`),
  CONSTRAINT `check_hours_spent` CHECK ((`hours_spent` >= 0)),
  CONSTRAINT `check_reconcile_order` CHECK (((`sr_reconcile` = _utf8mb4'Pending') or (`jr_reconcile` = _utf8mb4'Approved'))),
  CONSTRAINT `check_trainee_completion` CHECK (((`jr_reconcile` = _utf8mb4'Pending') or (`status` = _utf8mb4'Completed')))
) ENGINE=InnoDB AUTO_INCREMENT=11 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `progress`
--

LOCK TABLES `progress` WRITE;
/*!40000 ALTER TABLE `progress` DISABLE KEYS */;
INSERT INTO `progress` VALUES (6,1,1,2.74,'Completed','2026-07-02','Approved','Approved','2026-08-15 03:59:42','2026-09-23 20:04:05',NULL,NULL,NULL,NULL),(7,1,2,2.00,'Completed','2026-07-03','Approved','Pending','2026-08-15 03:59:42','2026-08-15 03:59:42',NULL,NULL,NULL,NULL),(8,1,3,3.00,'Completed','2026-11-17','Pending','Pending','2026-08-15 03:59:42','2026-11-17 11:28:56',5,NULL,NULL,NULL),(9,2,1,1.00,'Completed','2026-07-02','Approved','Approved','2026-08-15 03:59:42','2026-08-15 03:59:42',NULL,NULL,NULL,NULL),(10,3,2,3.00,NULL,NULL,'Pending','Pending','2026-08-15 03:59:42','2026-08-15 03:59:42',NULL,NULL,NULL,NULL);
/*!40000 ALTER TABLE `progress` ENABLE KEYS */;
UNLOCK TABLES;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
/*!50003 CREATE*/ /*!50017 DEFINER=`Admin`@`localhost`*/ /*!50003 TRIGGER `trg_progress_completed` BEFORE UPDATE ON `progress` FOR EACH ROW BEGIN
    -- 1. Completion date & stage reset when topic status changes
    IF NEW.status = 'Completed' AND OLD.status <> 'Completed' THEN
        SET NEW.completed_on = CURRENT_DATE();
    ELSEIF NEW.status <> 'Completed' THEN
        SET NEW.completed_on = NULL;
        SET NEW.jr_reconcile = 'Pending';
        SET NEW.jr_reconciler_id = NULL;
        SET NEW.jr_approved_on = NULL;
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
    END IF;

    -- 2. Junior Reconcile timestamp & Senior reset if Junior is no longer Approved
    IF NEW.jr_reconcile = 'Approved' AND OLD.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.jr_reconcile <> 'Approved' THEN
        SET NEW.jr_approved_on = NULL;
        SET NEW.sr_reconcile = 'Pending';
        SET NEW.sr_reconciler_id = NULL;
        SET NEW.sr_approved_on = NULL;
    END IF;

    -- 3. Senior Reconcile timestamp
    IF NEW.sr_reconcile = 'Approved' AND OLD.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = CURRENT_TIMESTAMP();
    ELSEIF NEW.sr_reconcile <> 'Approved' THEN
        SET NEW.sr_approved_on = NULL;
    END IF;
END */;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Table structure for table `roles`
--

DROP TABLE IF EXISTS `roles`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `roles` (
  `role_id` int NOT NULL AUTO_INCREMENT,
  `role_name` varchar(50) NOT NULL,
  PRIMARY KEY (`role_id`),
  UNIQUE KEY `role_name` (`role_name`),
  UNIQUE KEY `role_name_2` (`role_name`),
  UNIQUE KEY `role_name_3` (`role_name`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `roles`
--

LOCK TABLES `roles` WRITE;
/*!40000 ALTER TABLE `roles` DISABLE KEYS */;
INSERT INTO `roles` VALUES (1,'Admin'),(2,'Reconciler'),(3,'Trainee');
/*!40000 ALTER TABLE `roles` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `topics`
--

DROP TABLE IF EXISTS `topics`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `topics` (
  `topic_id` int NOT NULL AUTO_INCREMENT,
  `module_id` int NOT NULL,
  `topic_name` varchar(100) NOT NULL,
  `target_hours` decimal(5,2) NOT NULL,
  `created_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP,
  `updated_at` timestamp NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
  `is_active` tinyint NOT NULL DEFAULT '1',
  PRIMARY KEY (`topic_id`),
  UNIQUE KEY `uq_topic_per_module` (`module_id`,`topic_name`),
  KEY `idx_topic_module` (`module_id`),
  CONSTRAINT `fk_topic_module` FOREIGN KEY (`module_id`) REFERENCES `modules` (`module_id`),
  CONSTRAINT `check_target_hours` CHECK ((`target_hours` > 0))
) ENGINE=InnoDB AUTO_INCREMENT=20 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `topics`
--

LOCK TABLES `topics` WRITE;
/*!40000 ALTER TABLE `topics` DISABLE KEYS */;
INSERT INTO `topics` VALUES (1,1,'Overview of Workbench',1.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(2,1,'Programming Guideline',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(3,1,'CREATE TABLE',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(4,1,'ALTER TABLE',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(5,1,'DROP TABLE',1.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(6,1,'INSERT',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(7,1,'UPDATE',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(8,1,'DELETE',1.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(9,1,'SELECT',3.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(10,1,'WHERE',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(11,1,'ORDER BY',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(12,1,'GROUP BY',3.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(13,1,'HAVING',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(14,1,'INNER JOIN',3.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(15,1,'LEFT JOIN',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(16,1,'RIGHT JOIN',2.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1),(17,1,'Aggregate Functions',4.00,'2026-08-15 04:01:40','2026-08-15 04:01:40',1);
/*!40000 ALTER TABLE `topics` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Temporary view structure for view `vw_memberprogressdashboard`
--

DROP TABLE IF EXISTS `vw_memberprogressdashboard`;
/*!50001 DROP VIEW IF EXISTS `vw_memberprogressdashboard`*/;
SET @saved_cs_client     = @@character_set_client;
/*!50503 SET character_set_client = utf8mb4 */;
/*!50001 CREATE VIEW `vw_memberprogressdashboard` AS SELECT 
 1 AS `member_id`,
 1 AS `member_name`,
 1 AS `batch_name`,
 1 AS `module_name`,
 1 AS `topic_name`,
 1 AS `status`,
 1 AS `hours_spent`,
 1 AS `target_hours`,
 1 AS `jr_reconcile`,
 1 AS `sr_reconcile`*/;
SET character_set_client = @saved_cs_client;

--
-- Dumping events for database 'trainingtracker'
--

--
-- Dumping routines for database 'trainingtracker'
--
/*!50003 DROP FUNCTION IF EXISTS `FormatHours` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` FUNCTION `FormatHours`(decimal_hours DECIMAL(5,2)) RETURNS varchar(20) CHARSET utf8mb4
    DETERMINISTIC
BEGIN
    DECLARE whole_hours INT;
    DECLARE minutes INT;
    DECLARE result VARCHAR(20);
    
    SET whole_hours = FLOOR(decimal_hours);
    SET minutes = ROUND((decimal_hours - whole_hours) * 60);
    
    SET result = CONCAT(whole_hours, 'h ', minutes, 'm');
    RETURN result;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 DROP PROCEDURE IF EXISTS `GetCompletionPercentage` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` PROCEDURE `GetCompletionPercentage`(
    IN  p_member_id INT,
    OUT p_percentage DECIMAL(5,2)
)
BEGIN
    DECLARE total_topics   INT;
    DECLARE done_topics    INT;

    SELECT COUNT(*) INTO total_topics
    FROM Progress WHERE member_id = p_member_id;

    SELECT COUNT(*) INTO done_topics
    FROM Progress WHERE member_id = p_member_id AND status = 'Completed';

    IF total_topics = 0 THEN
        SET p_percentage = 0.00;
    ELSE
        SET p_percentage = (done_topics / total_topics) * 100;
    END IF;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 DROP PROCEDURE IF EXISTS `GetMemberProgressReport` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` PROCEDURE `GetMemberProgressReport`(IN p_member_id INT)
BEGIN
    SELECT 
        mo.module_name,
        t.topic_name,
        t.target_hours,
        p.hours_spent,
        p.status,
        p.completed_on,
        p.jr_reconcile,
        p.sr_reconcile
    FROM Progress p
    JOIN Topics t     ON p.topic_id  = t.topic_id
    JOIN Modules mo   ON t.module_id = mo.module_id
    WHERE p.member_id = p_member_id
    ORDER BY mo.module_name, t.topic_name;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 DROP PROCEDURE IF EXISTS `GetMembersByBatch` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` PROCEDURE `GetMembersByBatch`(IN p_batch_id INT)
BEGIN
    SELECT 
        m.member_id,
        m.member_name,
        m.email,
        m.phone_no,
        r.role_name
    FROM Members m
    JOIN Roles r ON m.role_id = r.role_id
    WHERE m.batch_id = p_batch_id;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 DROP PROCEDURE IF EXISTS `RegisterMember` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` PROCEDURE `RegisterMember`(
    IN p_name     VARCHAR(100),
    IN p_email    VARCHAR(100),
    IN p_password VARCHAR(255),
    IN p_role_id  INT,
    IN p_batch_id INT
)
BEGIN
    -- Check for duplicate email
    IF EXISTS (SELECT 1 FROM Members WHERE email = p_email) THEN
        SIGNAL SQLSTATE '45000'
        SET MESSAGE_TEXT = 'Email already exists. Please use a different email.';
    ELSE
        INSERT INTO Members (member_name, email, password, role_id, batch_id)
        VALUES (p_name, p_email, p_password, p_role_id, p_batch_id);

        -- Return the newly created member_id
        SELECT LAST_INSERT_ID() AS new_member_id;
    END IF;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;
/*!50003 DROP PROCEDURE IF EXISTS `SendTopicReminders` */;
/*!50003 SET @saved_cs_client      = @@character_set_client */ ;
/*!50003 SET @saved_cs_results     = @@character_set_results */ ;
/*!50003 SET @saved_col_connection = @@collation_connection */ ;
/*!50003 SET character_set_client  = utf8mb4 */ ;
/*!50003 SET character_set_results = utf8mb4 */ ;
/*!50003 SET collation_connection  = utf8mb4_0900_ai_ci */ ;
/*!50003 SET @saved_sql_mode       = @@sql_mode */ ;
/*!50003 SET sql_mode              = 'ONLY_FULL_GROUP_BY,STRICT_TRANS_TABLES,NO_ZERO_IN_DATE,NO_ZERO_DATE,ERROR_FOR_DIVISION_BY_ZERO,NO_ENGINE_SUBSTITUTION' */ ;
DELIMITER ;;
CREATE DEFINER=`Admin`@`localhost` PROCEDURE `SendTopicReminders`(IN p_batch_id INT)
BEGIN
    -- Variables to hold values fetched by the cursor
    DECLARE v_member_id   INT;
    DECLARE v_topic_id    INT;
    DECLARE v_topic_name  VARCHAR(100);
    DECLARE done          INT DEFAULT 0;
    DECLARE v_message     VARCHAR(1000);

    -- Cursor: Find all member-topic pairs that are 'Not Started' in this batch
    DECLARE reminder_cursor CURSOR FOR
        SELECT p.member_id, p.topic_id, t.topic_name
        FROM Progress p
        JOIN Members m ON p.member_id = m.member_id
        JOIN Topics  t ON p.topic_id  = t.topic_id
        WHERE m.batch_id = p_batch_id
          AND p.status   = 'Not Started';

    -- Handler: When cursor has no more rows, set done = 1 to exit loop
    DECLARE CONTINUE HANDLER FOR NOT FOUND SET done = 1;

    OPEN reminder_cursor;

    reminder_loop: LOOP
        -- Fetch one row at a time into variables
        FETCH reminder_cursor INTO v_member_id, v_topic_id, v_topic_name;

        -- If no more rows, exit the loop
        IF done = 1 THEN
            LEAVE reminder_loop;
        END IF;

        -- Build a personalized reminder message
        SET v_message = CONCAT('Reminder: You have not started the topic "', v_topic_name, '" yet. Please begin as soon as possible.');

        -- Insert a discussion/notification message for this member
        INSERT INTO Discussions (batch_id, topic_id, member_id, message)
        VALUES (p_batch_id, v_topic_id, v_member_id, v_message);

    END LOOP;

    CLOSE reminder_cursor;

    SELECT 'Reminders sent successfully for all pending members.' AS result;
END ;;
DELIMITER ;
/*!50003 SET sql_mode              = @saved_sql_mode */ ;
/*!50003 SET character_set_client  = @saved_cs_client */ ;
/*!50003 SET character_set_results = @saved_cs_results */ ;
/*!50003 SET collation_connection  = @saved_col_connection */ ;

--
-- Final view structure for view `vw_memberprogressdashboard`
--

/*!50001 DROP VIEW IF EXISTS `vw_memberprogressdashboard`*/;
/*!50001 SET @saved_cs_client          = @@character_set_client */;
/*!50001 SET @saved_cs_results         = @@character_set_results */;
/*!50001 SET @saved_col_connection     = @@collation_connection */;
/*!50001 SET character_set_client      = utf8mb4 */;
/*!50001 SET character_set_results     = utf8mb4 */;
/*!50001 SET collation_connection      = utf8mb4_0900_ai_ci */;
/*!50001 CREATE ALGORITHM=UNDEFINED */
/*!50013 DEFINER=`Admin`@`localhost` SQL SECURITY DEFINER */
/*!50001 VIEW `vw_memberprogressdashboard` AS select `m`.`member_id` AS `member_id`,`m`.`member_name` AS `member_name`,coalesce(`b`.`batch_name`,'Unassigned') AS `batch_name`,`mo`.`module_name` AS `module_name`,`t`.`topic_name` AS `topic_name`,`p`.`status` AS `status`,`p`.`hours_spent` AS `hours_spent`,`t`.`target_hours` AS `target_hours`,`p`.`jr_reconcile` AS `jr_reconcile`,`p`.`sr_reconcile` AS `sr_reconcile` from ((((`progress` `p` join `members` `m` on((`p`.`member_id` = `m`.`member_id`))) left join `batches` `b` on((`m`.`batch_id` = `b`.`batch_id`))) join `topics` `t` on((`p`.`topic_id` = `t`.`topic_id`))) join `modules` `mo` on((`t`.`module_id` = `mo`.`module_id`))) where ((`m`.`is_active` = 1) and (`mo`.`is_active` = 1) and (`t`.`is_active` = 1)) */;
/*!50001 SET character_set_client      = @saved_cs_client */;
/*!50001 SET character_set_results     = @saved_cs_results */;
/*!50001 SET collation_connection      = @saved_col_connection */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-14 21:52:16
